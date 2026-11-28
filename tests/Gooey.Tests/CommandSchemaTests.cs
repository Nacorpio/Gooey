using System.Text.Json.Nodes;
using Gooey.Commands;

/// <summary>Tests the description and parameter schema the source generator gives each Command, which Agents read to call it as a tool.</summary>
public sealed class CommandSchemaTests
{
    /// <summary>Checks the parameter schema of a Command with required, optional, nullable, enum and list parameters.</summary>
    [Test]
    public async Task The_parameter_schema_covers_types_optional_parameters_and_defaults()
    {
        var expected = JsonNode.Parse("""
            {
              "type": "object",
              "properties": {
                "Query": { "type": "string", "description": "The text to search for." },
                "Limit": { "type": "integer", "description": "The most results to return.", "default": 20 },
                "MinScore": { "type": "number", "description": "The lowest score, from 0 to 1.", "default": 0.5 },
                "CaseSensitive": { "type": "boolean", "description": "Whether letter case must match.", "default": false },
                "Scope": { "type": "string", "enum": ["Everywhere", "Open", "Selection"], "description": "Where to search.", "default": "Open" },
                "Tags": { "type": "array", "items": { "type": "string" }, "description": "Only items with all of these tags." },
                "Folder": { "type": ["string", "null"], "description": "The folder to search in, or all folders when null.", "default": null },
                "Page": { "type": ["integer", "null"], "default": null },
                "Separator": { "type": "string", "minLength": 1, "maxLength": 1, "description": "The character between results.", "default": "," }
              },
              "required": ["Query", "Tags"],
              "additionalProperties": false
            }
            """);

        var schema = JsonNode.Parse(SearchItems.Descriptor.ParameterSchema);

        await Assert.That(JsonNode.DeepEquals(schema, expected)).IsTrue().Because(SearchItems.Descriptor.ParameterSchema);
    }

    /// <summary>Checks that the record's XML summary becomes the Command's description, with references written as plain text.</summary>
    [Test]
    public async Task The_summary_becomes_the_command_description()
    {
        var description = SearchItems.Descriptor.Description;

        await Assert.That(description).IsEqualTo("Searches the items of the current SearchScope and selects the matches. Returns nothing.");
    }

    /// <summary>Checks that the registry exposes the name, description, parameter schema and Command Risk of a registered Command.</summary>
    [Test]
    public async Task The_registry_exposes_name_description_schema_and_risk()
    {
        var registry = new CommandRegistry();
        registry.Register<SearchItems>(static _ => { });

        var descriptor = registry.Descriptors.Single();

        await Assert.That(descriptor.Name).IsEqualTo("item.search");
        await Assert.That(descriptor.Description).IsEqualTo(SearchItems.Descriptor.Description);
        await Assert.That(descriptor.ParameterSchema).IsEqualTo(SearchItems.Descriptor.ParameterSchema);
        await Assert.That(descriptor.Risk).IsEqualTo(CommandRisk.Safe);
    }

    /// <summary>Checks that a Command without parameters has an empty object schema.</summary>
    [Test]
    public async Task A_command_without_parameters_has_an_empty_object_schema()
    {
        var expected = JsonNode.Parse("""{ "type": "object", "properties": {}, "additionalProperties": false }""");

        var schema = JsonNode.Parse(ClearSearch.Descriptor.ParameterSchema);

        await Assert.That(JsonNode.DeepEquals(schema, expected)).IsTrue().Because(ClearSearch.Descriptor.ParameterSchema);
    }
}

/// <summary>Where a search looks.</summary>
public enum SearchScope
{
    /// <summary>Every item.</summary>
    Everywhere,

    /// <summary>The items in open documents.</summary>
    Open,

    /// <summary>The selected items.</summary>
    Selection,
}

/// <summary>
/// Searches the items of the current <see cref="SearchScope"/>
/// and selects the matches. Returns <c>nothing</c>.
/// </summary>
/// <param name="Query">The text to search for.</param>
/// <param name="Tags">Only items with all of these tags.</param>
/// <param name="Limit">The most results to return.</param>
/// <param name="MinScore">The lowest score, from 0 to 1.</param>
/// <param name="CaseSensitive">Whether letter case must match.</param>
/// <param name="Scope">Where to search.</param>
/// <param name="Folder">The folder to search in, or all folders when <see langword="null"/>.</param>
/// <param name="Page"></param>
/// <param name="Separator">The character between results.</param>
[Command("item.search", Risk = CommandRisk.Safe)]
public sealed partial record SearchItems(
    string Query,
    IReadOnlyList<string> Tags,
    int Limit = 20,
    double MinScore = 0.5,
    bool CaseSensitive = false,
    SearchScope Scope = SearchScope.Open,
    string? Folder = null,
    int? Page = null,
    char Separator = ',');

/// <summary>Clears the search box.</summary>
[Command("item.clear-search", Risk = CommandRisk.Safe)]
public sealed partial record ClearSearch;
