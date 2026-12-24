using Gooey.Ai;

/// <summary>Tests the Budget decorator with a fake provider and a fake clock.</summary>
public sealed class AiBudgetTests
{
    /// <summary>A request to any model.</summary>
    private static readonly AiChatRequest _request = new("m", [AiChatMessage.User("Hi")]);

    /// <summary>Creates a provider that answers with <paramref name="usage"/>.</summary>
    private static FakeChat Chat(AiUsage usage) => new(usage);

    /// <summary>Checks that a decorator has the identity of the provider it wraps.</summary>
    [Test]
    public async Task The_decorator_has_the_identity_and_models_of_the_wrapped_provider()
    {
        var inner = Chat(new AiUsage(1, 1));
        var budgeted = new AiBudgetProvider(inner, new AiBudget(AiBudgetScope.Session, AiBudgetLimit.OfTokens(100)));

        await Assert.That(budgeted.Id).IsEqualTo("fake");
        await Assert.That(budgeted.DisplayName).IsEqualTo("Fake");
        await Assert.That((await budgeted.ListModelsAsync()).Count).IsEqualTo(0);
    }

    /// <summary>Checks the token limit of a session being reached after some requests.</summary>
    [Test]
    public async Task A_session_token_limit_stops_requests_once_it_is_reached()
    {
        var inner = Chat(new AiUsage(30, 20));
        var budget = new AiBudget(AiBudgetScope.Session, AiBudgetLimit.OfTokens(100));
        var chat = new AiBudgetProvider(inner, budget);

        await chat.CompleteAsync(_request);
        await Assert.That(budget.Status.RemainingTokens).IsEqualTo(50L);
        await chat.CompleteAsync(_request);
        await Assert.That(budget.Status.IsExhausted).IsTrue();

        var failure = await Assert.ThrowsAsync<AiException>(async () => await chat.CompleteAsync(_request));

        await Assert.That(failure!.Error.Kind).IsEqualTo(AiErrorKind.QuotaExceeded);
        await Assert.That(inner.Calls).IsEqualTo(2);
    }

    /// <summary>Checks that the request that crosses the limit completes, and the remaining budget never goes below zero.</summary>
    [Test]
    public async Task The_request_that_crosses_the_limit_completes_and_the_remaining_budget_stops_at_zero()
    {
        var budget = new AiBudget(AiBudgetScope.Session, AiBudgetLimit.OfTokens(10));
        var chat = new AiBudgetProvider(Chat(new AiUsage(30, 20)), budget);

        var response = await chat.CompleteAsync(_request);

        await Assert.That(response.Usage.TotalTokens).IsEqualTo(50);
        await Assert.That(budget.Status.RemainingTokens).IsEqualTo(0L);
        await Assert.That(budget.Status.UsedTokens).IsEqualTo(50L);
    }

    /// <summary>Checks a cost limit for an agent, and that a response without cost counts none.</summary>
    [Test]
    public async Task An_agent_cost_limit_counts_the_reported_cost()
    {
        var budget = new AiBudget(AiBudgetScope.Agent, AiBudgetLimit.OfCost(0.10m));
        var chat = new AiBudgetProvider(Chat(new AiUsage(1, 1, Cost: 0.06m)), budget);
        var other = new AiBudgetProvider(Chat(new AiUsage(1, 1, Cost: 0.06m)), new AiBudget(AiBudgetScope.Agent, AiBudgetLimit.OfCost(0.10m)));

        await chat.CompleteAsync(_request);
        await Assert.That(budget.Status.RemainingCost).IsEqualTo(0.04m);
        await chat.CompleteAsync(_request);

        var failure = await Assert.ThrowsAsync<AiException>(async () => await chat.CompleteAsync(_request));
        await Assert.That(failure!.Error.Kind).IsEqualTo(AiErrorKind.QuotaExceeded);
        await Assert.That(failure.Error.Message).Contains("agent");

        // Another agent has its own budget.
        await other.CompleteAsync(_request);
    }

    /// <summary>Checks that a response without a cost does not count against a cost limit.</summary>
    [Test]
    public async Task A_response_without_a_cost_counts_no_cost()
    {
        var budget = new AiBudget(AiBudgetScope.Session, AiBudgetLimit.OfCost(0.01m));
        var chat = new AiBudgetProvider(Chat(new AiUsage(5, 5)), budget);

        await chat.CompleteAsync(_request);
        await chat.CompleteAsync(_request);

        await Assert.That(budget.Status.UsedCost).IsEqualTo(0m);
        await Assert.That(budget.Status.UsedTokens).IsEqualTo(20L);
    }

    /// <summary>Checks that a daily budget starts again on a new day and not before.</summary>
    [Test]
    public async Task A_daily_limit_resets_when_the_day_changes()
    {
        var clock = new ManualTime(new DateTimeOffset(2026, 12, 24, 23, 0, 0, TimeSpan.Zero));
        var budget = new AiBudget(AiBudgetScope.Day, AiBudgetLimit.OfTokens(10), clock);
        var chat = new AiBudgetProvider(Chat(new AiUsage(6, 6)), budget);

        await chat.CompleteAsync(_request);
        clock.Now = clock.Now.AddMinutes(30);
        await Assert.That(async () => await chat.CompleteAsync(_request)).Throws<AiException>();

        clock.Now = clock.Now.AddHours(1);
        await Assert.That(budget.Status.UsedTokens).IsEqualTo(0L);
        await chat.CompleteAsync(_request);
        await Assert.That(budget.Status.UsedTokens).IsEqualTo(12L);
    }

    /// <summary>Checks that a session budget never resets with time.</summary>
    [Test]
    public async Task A_session_limit_does_not_reset_when_the_day_changes()
    {
        var clock = new ManualTime(new DateTimeOffset(2026, 12, 24, 23, 0, 0, TimeSpan.Zero));
        var budget = new AiBudget(AiBudgetScope.Session, AiBudgetLimit.OfTokens(10), clock);
        await new AiBudgetProvider(Chat(new AiUsage(6, 6)), budget).CompleteAsync(_request);

        clock.Now = clock.Now.AddDays(2);

        await Assert.That(budget.Status.IsExhausted).IsTrue();
    }

    /// <summary>Checks that every budget has to have room and every budget is counted.</summary>
    [Test]
    public async Task Several_budgets_must_all_have_room_and_all_count_the_usage()
    {
        var session = new AiBudget(AiBudgetScope.Session, AiBudgetLimit.OfTokens(1000));
        var day = new AiBudget(AiBudgetScope.Day, AiBudgetLimit.OfTokens(20));
        var chat = new AiBudgetProvider(Chat(new AiUsage(10, 10)), session, day);

        await chat.CompleteAsync(_request);
        var failure = await Assert.ThrowsAsync<AiException>(async () => await chat.CompleteAsync(_request));

        await Assert.That(session.Status.UsedTokens).IsEqualTo(20L);
        await Assert.That(failure!.Error.Message).Contains("daily");
    }

    /// <summary>Checks that a limit can be set in cost and tokens at once and either one stops requests.</summary>
    [Test]
    public async Task A_limit_in_cost_and_tokens_stops_at_whichever_is_reached_first()
    {
        var budget = new AiBudget(AiBudgetScope.Session, new AiBudgetLimit(MaxCost: 1m, MaxTokens: 10));
        var chat = new AiBudgetProvider(Chat(new AiUsage(6, 6, Cost: 0.01m)), budget);

        await chat.CompleteAsync(_request);

        await Assert.That(budget.Status.IsExhausted).IsTrue();
        await Assert.That(budget.Status.RemainingCost).IsEqualTo(0.99m);
    }

    /// <summary>Checks that Reset starts the counts again.</summary>
    [Test]
    public async Task Reset_starts_the_counts_again()
    {
        var budget = new AiBudget(AiBudgetScope.Session, AiBudgetLimit.OfTokens(5));
        await new AiBudgetProvider(Chat(new AiUsage(6, 6)), budget).CompleteAsync(_request);

        budget.Reset();

        await Assert.That(budget.Status.RemainingTokens).IsEqualTo(5L);
    }

    /// <summary>Checks that a streamed request is refused when the budget is used up, and counts the usage event.</summary>
    [Test]
    public async Task A_streamed_request_counts_its_usage_event_and_is_refused_once_the_budget_is_used_up()
    {
        var inner = Chat(new AiUsage(8, 8));
        var budget = new AiBudget(AiBudgetScope.Session, AiBudgetLimit.OfTokens(10));
        var chat = new AiBudgetStreamingProvider<FakeChat>(inner, budget);

        var count = 0;
        await foreach (var _ in chat.StreamAsync(_request))
            count++;

        await Assert.That(count).IsEqualTo(2);
        await Assert.That(budget.Status.UsedTokens).IsEqualTo(16L);
        await Assert.That(() => chat.StreamAsync(_request)).Throws<AiException>();
    }

    /// <summary>Checks that a limit has to be set and not be negative.</summary>
    [Test]
    public async Task A_budget_needs_a_limit_that_is_not_negative()
    {
        await Assert.That(() => new AiBudget(AiBudgetScope.Session, new AiBudgetLimit())).Throws<ArgumentException>();
        await Assert.That(() => new AiBudget(AiBudgetScope.Session, AiBudgetLimit.OfTokens(-1))).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => new AiBudgetProvider(Chat(default))).Throws<ArgumentException>();
    }

    /// <summary>A clock that the test moves.</summary>
    private sealed class ManualTime(DateTimeOffset start) : TimeProvider
    {
        /// <summary>Gets or sets the current time.</summary>
        public DateTimeOffset Now { get; set; } = start;

        /// <inheritdoc/>
        public override DateTimeOffset GetUtcNow() => Now;
    }

    /// <summary>A provider that answers every request with one usage.</summary>
    private sealed class FakeChat(AiUsage usage) : IAiChatProvider, IAiStreamingProvider
    {
        /// <summary>Gets the number of requests that reached the provider.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        public string Id => "fake";

        /// <inheritdoc/>
        public string DisplayName => "Fake";

        /// <inheritdoc/>
        public ValueTask<IReadOnlyList<AiModel>> ListModelsAsync(CancellationToken cancellationToken = default) => ValueTask.FromResult<IReadOnlyList<AiModel>>([]);

        /// <inheritdoc/>
        public ValueTask<AiChatResponse> CompleteAsync(AiChatRequest request, CancellationToken cancellationToken = default)
        {
            Calls++;
            return ValueTask.FromResult(new AiChatResponse("ok", AiFinishReason.Stop, usage, request.Model));
        }

        /// <inheritdoc/>
        public async IAsyncEnumerable<AiStreamEvent> StreamAsync(AiChatRequest request, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            Calls++;
            yield return usage;
            yield return new AiCompleted(AiFinishReason.Stop);
            await Task.CompletedTask;
        }
    }
}
