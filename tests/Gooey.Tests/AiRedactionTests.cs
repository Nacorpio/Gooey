using Gooey.Ai;

/// <summary>Tests the Redaction decorator and its built-in rules with a fake provider that records what it receives.</summary>
public sealed class AiRedactionTests
{
    /// <summary>Sends one user message through a redaction decorator and returns what the inner provider saw.</summary>
    private static async Task<AiChatRequest> Seen(string text, params IAiRedactionRule[] rules)
    {
        var inner = new Recorder();
        await new AiRedactionProvider(inner, rules).CompleteAsync(new AiChatRequest("m", [AiChatMessage.User(text)]));
        return inner.Last!;
    }

    /// <summary>Checks that configured literal secrets are removed, longest first, everywhere they appear.</summary>
    [Test]
    public async Task Literal_secrets_are_removed_everywhere_and_the_longest_goes_first()
    {
        var seen = await Seen("pw hunter2 and hunter2-extra, again hunter2", new AiLiteralRedactionRule(["hunter2", "hunter2-extra", ""]));

        await Assert.That(seen.Messages[0].Text).IsEqualTo("pw [REDACTED] and [REDACTED], again [REDACTED]");
    }

    /// <summary>Checks the replacement text of a literal rule.</summary>
    [Test]
    public async Task A_literal_rule_uses_its_replacement_text()
    {
        var seen = await Seen("host db.internal", new AiLiteralRedactionRule(["db.internal"], "<host>"));

        await Assert.That(seen.Messages[0].Text).IsEqualTo("host <host>");
    }

    /// <summary>Checks the built-in key patterns.</summary>
    [Test]
    [Arguments("key sk-or-v1-0123456789abcdef0123456789abcdef end")]
    [Arguments("key sk-ant-api03-ABCDEFGHIJKLMNOPQRSTUV end")]
    [Arguments("aws AKIAIOSFODNN7EXAMPLE end")]
    [Arguments("gh ghp_0123456789abcdefghijklmnopqrstuvwxyz end")]
    [Arguments("slack xoxb-1234567890-abcdefghij end")]
    [Arguments("Authorization: Bearer abcdefghijklmnopqrstuvwxyz0123456789 end")]
    public async Task Api_keys_are_removed(string text)
    {
        var seen = await Seen(text, AiPatternRedactionRule.ApiKeys);

        await Assert.That(seen.Messages[0].Text).Contains("[API KEY]");
        await Assert.That(seen.Messages[0].Text).EndsWith(" end");
        await Assert.That(seen.Messages[0].Text).DoesNotContain("0123456789abcdef");
        await Assert.That(seen.Messages[0].Text).DoesNotContain("AKIAIOSFODNN7EXAMPLE");
    }

    /// <summary>Checks that ordinary text is left alone by the key rule.</summary>
    [Test]
    public async Task Text_that_is_not_a_key_is_left_alone()
    {
        const string text = "The sky-high price of a task-list is 5 dollars.";

        var seen = await Seen(text, AiPatternRedactionRule.ApiKeys, AiPatternRedactionRule.EmailAddresses);

        await Assert.That(seen.Messages[0].Text).IsEqualTo(text);
    }

    /// <summary>Checks the email address rule.</summary>
    [Test]
    public async Task Email_addresses_are_removed()
    {
        var seen = await Seen("Mail jane.doe+x@mail.example.co.uk or bob@example.com, not @handle.", AiPatternRedactionRule.EmailAddresses);

        await Assert.That(seen.Messages[0].Text).IsEqualTo("Mail [EMAIL] or [EMAIL], not @handle.");
    }

    /// <summary>Checks that a custom pattern rule replaces its replacement literally.</summary>
    [Test]
    public async Task A_pattern_rule_takes_its_replacement_literally()
    {
        var seen = await Seen("id 42", new AiPatternRedactionRule(new System.Text.RegularExpressions.Regex(@"\d+"), "$1"));

        await Assert.That(seen.Messages[0].Text).IsEqualTo("id $1");
    }

    /// <summary>Checks that the original text never reaches the inner provider, in any message or in a streamed request.</summary>
    [Test]
    public async Task The_original_text_never_reaches_the_inner_provider()
    {
        var inner = new Recorder();
        var chat = new AiRedactionStreamingProvider<Recorder>(inner, [new AiLiteralRedactionRule(["hunter2"]), AiPatternRedactionRule.EmailAddresses]);
        var request = new AiChatRequest("m", [AiChatMessage.System("pw hunter2"), AiChatMessage.User("me@example.com"), AiChatMessage.Assistant("fine")])
        {
            MaxTokens = 7,
        };

        await chat.CompleteAsync(request);
        var complete = inner.Last!;
        await foreach (var _ in chat.StreamAsync(request))
        {
        }

        foreach (var seen in new[] { complete, inner.Last! })
        {
            await Assert.That(string.Join('|', seen.Messages.Select(static message => message.Text))).IsEqualTo("pw [REDACTED]|[EMAIL]|fine");
            await Assert.That(seen.Messages[0].Role).IsEqualTo(AiChatRole.System);
            await Assert.That(seen.MaxTokens).IsEqualTo(7);
        }

        await Assert.That(request.Messages[0].Text).IsEqualTo("pw hunter2");
    }

    /// <summary>Checks that rules run in the order given.</summary>
    [Test]
    public async Task Rules_run_in_the_order_given()
    {
        var seen = await Seen("a", new Append("b"), new Append("c"));

        await Assert.That(seen.Messages[0].Text).IsEqualTo("abc");
    }

    /// <summary>Checks that a decorator composes with another one, which then sees the redacted request.</summary>
    [Test]
    public async Task A_decorator_around_the_redaction_sees_the_original_and_one_inside_sees_the_redacted_request()
    {
        var inner = new Recorder();
        var inside = new Recorder(inner);
        var chat = new AiRedactionProvider(inside, [new AiLiteralRedactionRule(["secret"])]);

        await chat.CompleteAsync(new AiChatRequest("m", [AiChatMessage.User("a secret")]));

        await Assert.That(inside.Last!.Messages[0].Text).IsEqualTo("a [REDACTED]");
    }

    /// <summary>A rule that appends text.</summary>
    private sealed class Append(string suffix) : IAiRedactionRule
    {
        /// <inheritdoc/>
        public string Redact(string text) => text + suffix;
    }

    /// <summary>A provider that records the last request it receives.</summary>
    private sealed class Recorder(IAiChatProvider? next = null) : IAiChatProvider, IAiStreamingProvider
    {
        /// <summary>Gets the last request received.</summary>
        public AiChatRequest? Last { get; private set; }

        /// <inheritdoc/>
        public string Id => "rec";

        /// <inheritdoc/>
        public string DisplayName => "Recorder";

        /// <inheritdoc/>
        public ValueTask<IReadOnlyList<AiModel>> ListModelsAsync(CancellationToken cancellationToken = default) => ValueTask.FromResult<IReadOnlyList<AiModel>>([]);

        /// <inheritdoc/>
        public ValueTask<AiChatResponse> CompleteAsync(AiChatRequest request, CancellationToken cancellationToken = default)
        {
            Last = request;
            return next is null ? ValueTask.FromResult(new AiChatResponse("ok", AiFinishReason.Stop, default, request.Model)) : next.CompleteAsync(request, cancellationToken);
        }

        /// <inheritdoc/>
        public async IAsyncEnumerable<AiStreamEvent> StreamAsync(AiChatRequest request, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            Last = request;
            yield return new AiCompleted(AiFinishReason.Stop);
            await Task.CompletedTask;
        }
    }
}
