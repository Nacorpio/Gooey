using Gooey.Ai;

/// <summary>Tests the credential sources and that a key never leaks into text output or exceptions.</summary>
public sealed class AiCredentialTests
{
    /// <summary>The secret that the tests look for in every text output.</summary>
    private const string Secret = "sk-test-0123456789-SECRET";

    /// <summary>The environment variable the tests set.</summary>
    private const string Variable = "GOOEY_AI_TESTS_KEY";

    /// <summary>Checks that the environment source returns the key of a mapped provider.</summary>
    [Test]
    public async Task The_environment_source_returns_the_key_of_a_mapped_provider()
    {
        Environment.SetEnvironmentVariable(Variable, Secret);
        var source = new EnvironmentCredentialSource(new Dictionary<string, string> { ["fake"] = Variable });

        var key = await source.GetKeyAsync("FAKE");
        Environment.SetEnvironmentVariable(Variable, null);

        await Assert.That(key!.Reveal()).IsEqualTo(Secret);
    }

    /// <summary>Checks that an unmapped provider and an unset variable both have no key.</summary>
    [Test]
    public async Task The_environment_source_has_no_key_for_an_unmapped_provider_or_an_unset_variable()
    {
        Environment.SetEnvironmentVariable(Variable, null);
        var source = new EnvironmentCredentialSource(new Dictionary<string, string> { ["fake"] = Variable });

        var unmapped = await source.GetKeyAsync("other");
        var unset = await source.GetKeyAsync("fake");

        await Assert.That(unmapped).IsNull();
        await Assert.That(unset).IsNull();
    }

    /// <summary>Checks that the text output of a key hides the secret.</summary>
    [Test]
    public async Task A_key_hides_its_secret_in_text_output()
    {
        var key = new AiApiKey(Secret);

        var text = key.ToString() + $"{key}" + string.Format("{0}", key);

        await Assert.That(text).DoesNotContain(Secret);
        await Assert.That(text).DoesNotContain("SECRET");
    }

    /// <summary>Checks that a rejected key does not put the value in the exception.</summary>
    [Test]
    public async Task Rejecting_an_empty_key_does_not_leak_a_value_into_the_exception()
    {
        var error = Assert.Throws<ArgumentException>(() => new AiApiKey(string.Empty));

        await Assert.That(error.ToString()).DoesNotContain(Secret);
    }

    /// <summary>Checks that the environment source's own text output does not contain the key.</summary>
    [Test]
    public async Task The_environment_source_hides_the_key_in_text_output()
    {
        Environment.SetEnvironmentVariable(Variable, Secret);
        var source = new EnvironmentCredentialSource(new Dictionary<string, string> { ["fake"] = Variable });
        await source.GetKeyAsync("fake");

        var text = source.ToString();
        Environment.SetEnvironmentVariable(Variable, null);

        await Assert.That(text).DoesNotContain(Secret);
    }

    /// <summary>Checks that an error built from a failed call carries no key.</summary>
    [Test]
    public async Task A_normalized_error_does_not_print_a_key_it_was_not_given()
    {
        var error = new AiError(AiErrorKind.Authentication, "The key was rejected.", "invalid_api_key");

        await Assert.That(error.ToString()).DoesNotContain(Secret);
    }
}
