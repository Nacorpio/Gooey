namespace Gooey.Ai;

/// <summary>Applies redaction rules to a chat request.</summary>
internal static class AiRedactor
{
    /// <summary>Removes secrets from the text of every message.</summary>
    /// <param name="request">The request.</param>
    /// <param name="rules">The rules, applied in order.</param>
    /// <returns>A copy of the request with the cleaned messages. The original is not changed.</returns>
    public static AiChatRequest Apply(AiChatRequest request, IReadOnlyList<IAiRedactionRule> rules)
    {
        var messages = new List<AiChatMessage>(request.Messages.Count);
        foreach (var message in request.Messages)
        {
            var text = message.Text;
            foreach (var rule in rules)
                text = rule.Redact(text);

            messages.Add(message with { Text = text });
        }

        return request with { Messages = messages };
    }
}
