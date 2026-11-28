using Gooey.Commands;

/// <summary>Tests parsing and comparing key chords.</summary>
public sealed class KeyChordTests
{
    /// <summary>Checks that a multi-key chord parses into its strokes and writes back in the canonical modifier order.</summary>
    [Test]
    public async Task A_multi_key_chord_parses_into_strokes_and_writes_modifiers_in_canonical_order()
    {
        var chord = KeyChord.Parse("shift+ctrl+k  Ctrl+s");

        await Assert.That(chord.Strokes.Count).IsEqualTo(2);
        await Assert.That(chord.Strokes[0]).IsEqualTo(new KeyStroke(KeyModifiers.Ctrl | KeyModifiers.Shift, "K"));
        await Assert.That(chord.ToString()).IsEqualTo("Ctrl+Shift+K Ctrl+S");
    }

    /// <summary>Checks that chords differing only in case and modifier order are equal.</summary>
    [Test]
    public async Task Chords_that_differ_only_in_case_and_modifier_order_are_equal()
    {
        var first = KeyChord.Parse("Alt+Ctrl+PageUp");
        var second = KeyChord.Parse("ctrl+alt+pageup");

        await Assert.That(first).IsEqualTo(second);
        await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());
    }

    /// <summary>Checks that the plus key itself can be bound.</summary>
    [Test]
    public async Task The_plus_key_can_be_written_after_a_modifier()
    {
        var chord = KeyChord.Parse("Ctrl++");

        await Assert.That(chord.Strokes[0]).IsEqualTo(new KeyStroke(KeyModifiers.Ctrl, "+"));
    }

    /// <summary>Checks that text that is not a chord does not parse.</summary>
    [Test]
    [Arguments("")]
    [Arguments("Ctrl+")]
    [Arguments("Ctrl")]
    [Arguments("Ctrl+Ctrl+K")]
    [Arguments("Hyper+K")]
    [Arguments("Ctrl+Nope+")]
    public async Task Text_that_is_not_a_chord_does_not_parse(string text)
    {
        var parsed = KeyChord.TryParse(text, out _);

        await Assert.That(parsed).IsFalse();
    }
}
