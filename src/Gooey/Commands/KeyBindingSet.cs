using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace Gooey.Commands;

/// <summary>A set of Key Bindings, loaded from data, that resolves key chords to Commands.</summary>
/// <remarks>
/// <para>Key Bindings are data, so an app ships defaults and users and Extensions change them without code. The data is a JSON array of objects with <c>key</c> (the chord), <c>command</c> (the Command name), and optional <c>args</c> (an object of strings, numbers, <c>true</c>, <c>false</c> or <c>null</c>, keyed by parameter name), <c>scope</c> and <c>allowInTextInput</c> (<c>true</c> to take typing keys while an Element that takes text has focus).</para>
/// <para>Loading never throws on bad data. Malformed entries, bindings to Commands that are not registered, and conflicts are listed in <see cref="Problems"/> with messages that name the chord and the Command, and the rest of the set still works.</para>
/// <para>Two bindings conflict when they are in the same scope and their chords are equal or one chord is the start of the other. The earlier binding keeps the chord. A binding in a scope wins over a binding that applies everywhere, which is not a conflict.</para>
/// <para>Whole-number arguments load as <see cref="int"/>, or <see cref="long"/> when they do not fit, and other numbers as <see cref="double"/>.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var set = KeyBindingSet.Load("""
///     [
///       { "key": "Enter", "command": "message.send", "scope": "composer" },
///       { "key": "Ctrl+K Ctrl+S", "command": "file.saveAll" }
///     ]
///     """, registry);
///
/// if (set.TryResolve(KeyChord.Parse("Enter"), "composer", out var binding))
///     registry.Invoke(binding.Command, binding.Arguments);
/// </code>
/// </example>
public sealed class KeyBindingSet
{
    /// <summary>The scope key of bindings that apply everywhere.</summary>
    private const string GlobalScope = "";

    /// <summary>The bindings that resolve, keyed by scope and chord.</summary>
    private readonly Dictionary<ScopedChord, KeyBinding> _resolved = new(ScopedChordComparer.Instance);

    /// <summary>The strokes that start a longer chord, keyed by scope and those strokes.</summary>
    private readonly HashSet<ScopedChord> _prefixes = new(ScopedChordComparer.Instance);

    /// <summary>The problems found while loading.</summary>
    private readonly List<KeyBindingProblem> _problems = [];

    /// <summary>The bindings that were accepted, in the order they were added.</summary>
    private readonly List<KeyBinding> _bindings = [];

    /// <summary>Creates a set of the given Key Bindings, checked against the Commands in a registry.</summary>
    /// <param name="bindings">The Key Bindings.</param>
    /// <param name="registry">The registry whose Commands the bindings may name.</param>
    public KeyBindingSet(IEnumerable<KeyBinding> bindings, CommandRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(registry);

        foreach (var binding in bindings)
            Add(binding, registry);
    }

    /// <summary>Gets the problems found in the bindings.</summary>
    public IReadOnlyList<KeyBindingProblem> Problems => _problems;

    /// <summary>Gets the bindings that resolve, in the order they were added.</summary>
    public IReadOnlyList<KeyBinding> Bindings => _bindings;

    /// <summary>Layers the Key Bindings of a user over default Key Bindings.</summary>
    /// <param name="registry">The registry whose Commands the bindings may name.</param>
    /// <param name="defaults">The default bindings, which an app ships.</param>
    /// <param name="user">The bindings of the user, which win over the defaults.</param>
    /// <returns>A set with the bindings of <paramref name="user"/> and the bindings of <paramref name="defaults"/> that no user binding takes over.</returns>
    /// <remarks>
    /// A default binding is dropped, without a problem, when a user binding in the same scope has its chord, starts it or extends it.
    /// A default in another scope is kept. The problems of both sets are kept, those of <paramref name="user"/> first.
    /// </remarks>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    public static KeyBindingSet Layer(CommandRegistry registry, KeyBindingSet defaults, KeyBindingSet user)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(defaults);
        ArgumentNullException.ThrowIfNull(user);

        var set = new KeyBindingSet([], registry);
        foreach (var binding in user._bindings)
            set.Add(binding, registry);

        foreach (var binding in defaults._bindings)
        {
            if (set.FindConflict(binding.Scope ?? GlobalScope, binding.Chord) is null)
                set.Add(binding, registry);
        }

        set._problems.InsertRange(0, user._problems);
        set._problems.InsertRange(user._problems.Count, defaults._problems);

        return set;
    }

    /// <summary>Loads a set of Key Bindings from a JSON array.</summary>
    /// <param name="json">The JSON array of bindings.</param>
    /// <param name="registry">The registry whose Commands the bindings may name.</param>
    /// <returns>The set.</returns>
    public static KeyBindingSet Load(string json, CommandRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(json);
        ArgumentNullException.ThrowIfNull(registry);

        var bindings = new List<KeyBinding>();
        var problems = new List<KeyBindingProblem>();
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                problems.Add(new(KeyBindingProblemKind.InvalidEntry, "Key Binding data must be a JSON array of bindings.", null));
            }
            else
            {
                var index = 0;
                foreach (var element in document.RootElement.EnumerateArray())
                {
                    if (TryReadBinding(element, out var binding, out var error))
                        bindings.Add(binding);
                    else
                        problems.Add(new(KeyBindingProblemKind.InvalidEntry, $"Key Binding entry {index}: {error}", null));

                    index++;
                }
            }
        }
        catch (JsonException exception)
        {
            problems.Add(new(KeyBindingProblemKind.InvalidEntry, $"Key Binding data is not valid JSON: {exception.Message}", null));
        }

        var set = new KeyBindingSet(bindings, registry);
        set._problems.InsertRange(0, problems);

        return set;
    }

    /// <summary>Finds the Key Binding for a chord, in a scope first and then among the bindings that apply everywhere.</summary>
    /// <param name="chord">The key chord that was pressed.</param>
    /// <param name="scope">The scope to look in first, or <see langword="null"/> for only the bindings that apply everywhere.</param>
    /// <param name="binding">The binding, or <see langword="null"/> when no binding has that chord.</param>
    /// <returns><see langword="true"/> when a binding has that chord.</returns>
    public bool TryResolve(KeyChord chord, string? scope, [NotNullWhen(true)] out KeyBinding? binding)
    {
        ArgumentNullException.ThrowIfNull(chord);

        return TryResolve(chord.AsSpan(), scope, out binding);
    }

    /// <summary>Finds the Key Binding for key strokes, in a scope first and then among the bindings that apply everywhere, without allocating.</summary>
    /// <param name="strokes">The key strokes that were pressed, in order.</param>
    /// <param name="scope">The scope to look in first, or <see langword="null"/> for only the bindings that apply everywhere.</param>
    /// <param name="binding">The binding, or <see langword="null"/> when no binding has those strokes.</param>
    /// <returns><see langword="true"/> when a binding has those strokes.</returns>
    public bool TryResolve(ReadOnlySpan<KeyStroke> strokes, string? scope, [NotNullWhen(true)] out KeyBinding? binding) =>
        (scope is not null && TryResolveIn(scope, strokes, out binding)) || TryResolveIn(null, strokes, out binding);

    /// <summary>Finds the Key Binding that is in one scope, not falling back to the bindings that apply everywhere.</summary>
    /// <param name="scope">The scope, or <see langword="null"/> for only the bindings that apply everywhere.</param>
    /// <param name="strokes">The key strokes that were pressed, in order.</param>
    /// <param name="binding">The binding, or <see langword="null"/> when that scope has none with those strokes.</param>
    /// <returns><see langword="true"/> when the scope has a binding with those strokes.</returns>
    internal bool TryResolveIn(string? scope, ReadOnlySpan<KeyStroke> strokes, [NotNullWhen(true)] out KeyBinding? binding) =>
        _resolved.GetAlternateLookup<ScopedStrokes>().TryGetValue(new(scope ?? GlobalScope, strokes), out binding);

    /// <summary>Checks whether a chord is the start of a longer bound chord, so the keyboard should wait for the next stroke.</summary>
    /// <param name="chord">The key strokes pressed so far.</param>
    /// <param name="scope">The scope to look in, besides the bindings that apply everywhere.</param>
    /// <returns><see langword="true"/> when a binding in the scope or everywhere has a longer chord that starts with <paramref name="chord"/>.</returns>
    public bool IsPrefix(KeyChord chord, string? scope)
    {
        ArgumentNullException.ThrowIfNull(chord);

        return IsPrefix(chord.AsSpan(), scope);
    }

    /// <summary>Checks whether key strokes are the start of a longer bound chord, without allocating.</summary>
    /// <param name="strokes">The key strokes pressed so far.</param>
    /// <param name="scope">The scope to look in, besides the bindings that apply everywhere.</param>
    /// <returns><see langword="true"/> when a binding in the scope or everywhere has a longer chord that starts with <paramref name="strokes"/>.</returns>
    public bool IsPrefix(ReadOnlySpan<KeyStroke> strokes, string? scope) =>
        (scope is not null && IsPrefixIn(scope, strokes)) || IsPrefixIn(null, strokes);

    /// <summary>Checks whether key strokes start a longer chord that is in one scope.</summary>
    /// <param name="scope">The scope, or <see langword="null"/> for only the bindings that apply everywhere.</param>
    /// <param name="strokes">The key strokes pressed so far.</param>
    /// <returns><see langword="true"/> when that scope has a longer chord that starts with <paramref name="strokes"/>.</returns>
    internal bool IsPrefixIn(string? scope, ReadOnlySpan<KeyStroke> strokes) =>
        _prefixes.GetAlternateLookup<ScopedStrokes>().Contains(new(scope ?? GlobalScope, strokes));

    /// <summary>Adds a binding so it resolves, or reports why it cannot.</summary>
    /// <param name="binding">The binding.</param>
    /// <param name="registry">The registry whose Commands the binding may name.</param>
    private void Add(KeyBinding binding, CommandRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(binding);

        if (!registry.TryGetDescriptor(binding.Command, out _))
        {
            Report(KeyBindingProblemKind.UnknownCommand, $"The Key Binding {binding.Chord} names the Command '{binding.Command}', which is not registered.", binding);
            return;
        }

        var scope = binding.Scope ?? GlobalScope;
        if (FindConflict(scope, binding.Chord) is { } existing)
        {
            Report(KeyBindingProblemKind.Conflict, $"The Key Binding {binding.Chord} for '{binding.Command}' conflicts with {existing.Chord} for '{existing.Command}' in {ScopeName(scope)}; the earlier binding is kept.", binding);
            return;
        }

        _resolved.Add(new(scope, binding.Chord), binding);
        _bindings.Add(binding);

        var strokes = binding.Chord.Strokes;
        for (var length = 1; length < strokes.Count; length++)
            _prefixes.Add(new(scope, new([.. strokes.Take(length)])));
    }

    /// <summary>Finds a binding in a scope whose chord equals a chord, starts it, or starts with it.</summary>
    /// <param name="scope">The scope key.</param>
    /// <param name="chord">The chord.</param>
    /// <returns>The conflicting binding, or <see langword="null"/> when there is none.</returns>
    private KeyBinding? FindConflict(string scope, KeyChord chord)
    {
        if (_resolved.TryGetValue(new(scope, chord), out var same))
            return same;

        var strokes = chord.Strokes;
        for (var length = 1; length < strokes.Count; length++)
        {
            if (_resolved.TryGetValue(new(scope, new([.. strokes.Take(length)])), out var shorter))
                return shorter;
        }

        if (_prefixes.Contains(new(scope, chord)))
            return _resolved.First(entry => entry.Key.Scope == scope && chord.IsPrefixOf(entry.Key.Chord)).Value;

        return null;
    }

    /// <summary>Records a problem with a binding.</summary>
    /// <param name="kind">The kind of problem.</param>
    /// <param name="message">The message.</param>
    /// <param name="binding">The binding.</param>
    private void Report(KeyBindingProblemKind kind, string message, KeyBinding binding) => _problems.Add(new(kind, message, binding));

    /// <summary>Names a scope for a problem message.</summary>
    /// <param name="scope">The scope key.</param>
    /// <returns>The scope's name in quotes, or <c>the global scope</c>.</returns>
    private static string ScopeName(string scope) => scope == GlobalScope ? "the global scope" : $"scope '{scope}'";

    /// <summary>Reads one binding from a JSON object.</summary>
    /// <param name="element">The JSON object with <c>key</c>, <c>command</c> and optional <c>args</c>, <c>scope</c> and <c>allowInTextInput</c>.</param>
    /// <param name="binding">The binding, or <see langword="null"/> when the entry is not valid.</param>
    /// <param name="error">Why the entry is not valid, or <see langword="null"/> when it is.</param>
    /// <returns><see langword="true"/> when the entry is a valid binding.</returns>
    private static bool TryReadBinding(JsonElement element, [NotNullWhen(true)] out KeyBinding? binding, [NotNullWhen(false)] out string? error)
    {
        binding = null;
        error = null;
        var allowInTextInput = element.ValueKind == JsonValueKind.Object && element.TryGetProperty("allowInTextInput", out var allow) && allow.ValueKind == JsonValueKind.True;

        if (element.ValueKind != JsonValueKind.Object)
            error = "it is not a JSON object.";
        else if (!TryGetString(element, "key", out var key) || !KeyChord.TryParse(key, out var chord))
            error = "'key' is missing or is not a valid key chord, such as \"Ctrl+K Ctrl+S\".";
        else if (!TryGetString(element, "command", out var command) || command.Length == 0)
            error = $"the binding for {chord} has no 'command' name.";
        else if (element.TryGetProperty("scope", out var scopeElement) && scopeElement.ValueKind is not (JsonValueKind.String or JsonValueKind.Null))
            error = $"the binding for {chord} has a 'scope' that is not a string.";
        else if (element.TryGetProperty("allowInTextInput", out var allowElement) && allowElement.ValueKind is not (JsonValueKind.True or JsonValueKind.False or JsonValueKind.Null))
            error = $"the binding for {chord} has an 'allowInTextInput' that is not true or false.";
        else if (!TryReadArguments(element, out var arguments))
            error = $"the binding for {chord} has 'args' that are not an object of strings, numbers, true, false or null.";
        else
            binding = new(chord, command, arguments, element.TryGetProperty("scope", out var scope) ? scope.GetString() : null, allowInTextInput);

        return binding is not null;
    }

    /// <summary>Reads a string property.</summary>
    /// <param name="element">The JSON object.</param>
    /// <param name="name">The property name.</param>
    /// <param name="value">The string, or <see langword="null"/> when the property is missing or not a string.</param>
    /// <returns><see langword="true"/> when the property is a string.</returns>
    private static bool TryGetString(JsonElement element, string name, [NotNullWhen(true)] out string? value)
    {
        value = element.TryGetProperty(name, out var property) && property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : null;

        return value is not null;
    }

    /// <summary>Reads the <c>args</c> object of a binding.</summary>
    /// <param name="element">The JSON object of the binding.</param>
    /// <param name="arguments">The arguments, empty when the binding has none.</param>
    /// <returns><see langword="true"/> when the binding has no <c>args</c> or valid ones.</returns>
    private static bool TryReadArguments(JsonElement element, out CommandArguments arguments)
    {
        arguments = CommandArguments.Empty;
        if (!element.TryGetProperty("args", out var argumentsElement) || argumentsElement.ValueKind == JsonValueKind.Null)
            return true;

        if (argumentsElement.ValueKind != JsonValueKind.Object)
            return false;

        var values = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var property in argumentsElement.EnumerateObject())
        {
            if (!TryReadValue(property.Value, out var value))
                return false;

            values[property.Name] = value;
        }

        arguments = new(values);

        return true;
    }

    /// <summary>Reads one argument value.</summary>
    /// <param name="element">The JSON value.</param>
    /// <param name="value">The value as a <see cref="string"/>, <see cref="bool"/>, <see cref="int"/>, <see cref="long"/>, <see cref="double"/> or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the value is a string, a number, <c>true</c>, <c>false</c> or <c>null</c>.</returns>
    private static bool TryReadValue(JsonElement element, out object? value)
    {
        value = element.ValueKind switch
        {
            JsonValueKind.String => element.GetString(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Number when element.TryGetInt32(out var number) => number,
            JsonValueKind.Number when element.TryGetInt64(out var number) => number,
            JsonValueKind.Number => element.GetDouble(),
            _ => null,
        };

        return value is not null || element.ValueKind == JsonValueKind.Null;
    }
}
