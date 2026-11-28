using System.Text;
using System.Xml;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Gooey.Generators;

/// <summary>The XML documentation of a Command record, as the plain text an Agent reads.</summary>
/// <param name="Summary">The summary of the record, or <see langword="null"/> when it has none or it is empty.</param>
/// <param name="Parameters">The documentation of each primary constructor parameter that has some, keyed by parameter name.</param>
internal sealed record CommandDocumentation(string? Summary, IReadOnlyDictionary<string, string> Parameters)
{
    /// <summary>Reads the documentation comments of a record from its declarations.</summary>
    /// <param name="type">The record.</param>
    /// <returns>The documentation, with an empty summary and no parameters when the record has no documentation comment.</returns>
    /// <remarks>It reads the comment trivia rather than <see cref="ISymbol.GetDocumentationCommentXml"/>, which is empty when the app does not generate a documentation file.</remarks>
    public static CommandDocumentation From(INamedTypeSymbol type)
    {
        string? summary = null;
        var parameters = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var reference in type.DeclaringSyntaxReferences)
        {
            var root = Parse(CommentText(reference.GetSyntax()));
            if (root is null)
                continue;

            if (summary is null && root.Element("summary") is { } summaryElement && Text(summaryElement) is { Length: > 0 } summaryText)
                summary = summaryText;

            foreach (var parameter in root.Elements("param"))
            {
                if (parameter.Attribute("name")?.Value is { Length: > 0 } name && Text(parameter) is { Length: > 0 } text && !parameters.ContainsKey(name))
                    parameters.Add(name, text);
            }
        }

        return new(summary, parameters);
    }

    /// <summary>Collects the documentation comment in front of a declaration, without the comment markers.</summary>
    /// <param name="declaration">The declaration.</param>
    /// <returns>The XML of the comment, empty when there is none.</returns>
    private static string CommentText(SyntaxNode declaration)
    {
        var text = new StringBuilder();

        foreach (var trivia in declaration.GetLeadingTrivia())
        {
            if (trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)
                || trivia.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia)
                || (trivia.IsKind(SyntaxKind.SingleLineCommentTrivia) && trivia.ToString().StartsWith("///", StringComparison.Ordinal))
                || (trivia.IsKind(SyntaxKind.MultiLineCommentTrivia) && trivia.ToString().StartsWith("/**", StringComparison.Ordinal)))
            {
                foreach (var line in trivia.ToFullString().Split('\n'))
                    text.Append(StripMarker(line.Trim())).Append('\n');
            }
        }

        return text.ToString();
    }

    /// <summary>Removes the comment marker from the start or end of one comment line.</summary>
    /// <param name="line">The trimmed line.</param>
    /// <returns>The line without <c>///</c>, <c>/**</c>, <c>*/</c> or a leading <c>*</c>.</returns>
    private static string StripMarker(string line)
    {
        if (line.StartsWith("///", StringComparison.Ordinal))
            return line.Substring(3);

        if (line.StartsWith("/**", StringComparison.Ordinal))
            line = line.Substring(3);

        if (line.EndsWith("*/", StringComparison.Ordinal))
            line = line.Substring(0, line.Length - 2);

        return line.StartsWith("*", StringComparison.Ordinal) ? line.Substring(1) : line;
    }

    /// <summary>Parses the XML of a documentation comment.</summary>
    /// <param name="xml">The XML, without comment markers.</param>
    /// <returns>The root element that holds the comment's elements, or <see langword="null"/> when the comment is empty or not well-formed.</returns>
    private static XElement? Parse(string xml)
    {
        if (string.IsNullOrWhiteSpace(xml))
            return null;

        try
        {
            return XElement.Parse($"<doc>{xml}</doc>", LoadOptions.None);
        }
        catch (XmlException)
        {
            return null;
        }
    }

    /// <summary>Renders the content of a documentation element as one line of plain text.</summary>
    /// <param name="element">The element, such as <c>summary</c> or <c>param</c>.</param>
    /// <returns>The text, with references replaced by their names and whitespace collapsed.</returns>
    private static string Text(XElement element)
    {
        var text = new StringBuilder();
        AppendText(element, text);

        return string.Join(" ", text.ToString().Split([' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>Appends the plain text of the nodes inside an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="text">The text to append to.</param>
    private static void AppendText(XElement element, StringBuilder text)
    {
        foreach (var node in element.Nodes())
        {
            if (node is XText literal)
            {
                text.Append(literal.Value);
                continue;
            }

            if (node is not XElement child)
                continue;

            switch (child.Name.LocalName)
            {
                case "see" or "seealso" when child.Attribute("langword") is { } langword:
                    text.Append(langword.Value);
                    break;
                case "see" or "seealso" when !child.IsEmpty:
                    AppendText(child, text);
                    break;
                case "see" or "seealso" when child.Attribute("cref") is { } cref:
                    text.Append(CrefName(cref.Value));
                    break;
                case "see" or "seealso" when child.Attribute("href") is { } href:
                    text.Append(href.Value);
                    break;
                case "paramref" or "typeparamref":
                    text.Append(child.Attribute("name")?.Value);
                    break;
                case "para" or "list" or "item" or "br" or "code":
                    text.Append(' ');
                    AppendText(child, text);
                    text.Append(' ');
                    break;
                default:
                    AppendText(child, text);
                    break;
            }
        }
    }

    /// <summary>Shortens a <c>cref</c> to the name a reader knows the symbol by.</summary>
    /// <param name="cref">The reference, such as <c>T:App.SearchScope</c> or <c>List{T}.Add(T)</c>.</param>
    /// <returns>The last name in the reference, such as <c>SearchScope</c> or <c>Add</c>.</returns>
    private static string CrefName(string cref)
    {
        if (cref.Length > 2 && cref[1] == ':')
            cref = cref.Substring(2);

        var parameters = cref.IndexOf('(');
        if (parameters >= 0)
            cref = cref.Substring(0, parameters);

        var path = new StringBuilder();
        var depth = 0;
        foreach (var character in cref)
        {
            if (character is '{' or '<')
                depth++;
            else if (character is '}' or '>')
                depth--;
            else if (depth == 0)
                path.Append(character);
        }

        var name = path.ToString();
        name = name.Substring(name.LastIndexOf('.') + 1);

        var arity = name.IndexOf('`');

        return arity >= 0 ? name.Substring(0, arity) : name;
    }
}
