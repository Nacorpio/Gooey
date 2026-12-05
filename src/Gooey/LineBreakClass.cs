namespace Gooey;

/// <summary>The line breaking classes of UAX 14 that remain after rule LB1, in the order <see cref="LineBreakTable"/> numbers them.</summary>
internal enum LineBreakClass : byte
{
    /// <summary>Alphabetic, and every character of the classes rule LB1 resolves to it.</summary>
    Alphabetic,

    /// <summary>A mandatory break.</summary>
    MandatoryBreak,

    /// <summary>A carriage return.</summary>
    CarriageReturn,

    /// <summary>A line feed.</summary>
    LineFeed,

    /// <summary>A combining mark.</summary>
    CombiningMark,

    /// <summary>A next line.</summary>
    NextLine,

    /// <summary>A word joiner.</summary>
    WordJoiner,

    /// <summary>A zero width space.</summary>
    ZeroWidthSpace,

    /// <summary>Non-breaking glue.</summary>
    Glue,

    /// <summary>A space.</summary>
    Space,

    /// <summary>A zero width joiner.</summary>
    ZeroWidthJoiner,

    /// <summary>A break may come before and after, as for an em dash.</summary>
    BreakBoth,

    /// <summary>A break may come after.</summary>
    BreakAfter,

    /// <summary>A break may come before.</summary>
    BreakBefore,

    /// <summary>A hyphen-minus.</summary>
    Hyphen,

    /// <summary>A contingent break, around an inline object.</summary>
    Contingent,

    /// <summary>Closing punctuation.</summary>
    Close,

    /// <summary>A closing parenthesis or bracket.</summary>
    CloseParenthesis,

    /// <summary>An exclamation or question mark.</summary>
    Exclamation,

    /// <summary>An inseparable leader, such as an ellipsis.</summary>
    Inseparable,

    /// <summary>A character that may not start a line, and the small kana rule LB1 resolves to it.</summary>
    Nonstarter,

    /// <summary>Opening punctuation of narrow width.</summary>
    Open,

    /// <summary>A quotation mark.</summary>
    Quotation,

    /// <summary>A separator within numbers.</summary>
    InfixSeparator,

    /// <summary>A digit.</summary>
    Numeric,

    /// <summary>A sign or unit after a number.</summary>
    Postfix,

    /// <summary>A sign or unit before a number.</summary>
    Prefix,

    /// <summary>A solidus.</summary>
    Symbol,

    /// <summary>An emoji that takes a skin tone.</summary>
    EmojiBase,

    /// <summary>A skin tone.</summary>
    EmojiModifier,

    /// <summary>A Hangul syllable of two jamo.</summary>
    HangulTwo,

    /// <summary>A Hangul syllable of three jamo.</summary>
    HangulThree,

    /// <summary>A Hebrew letter.</summary>
    HebrewLetter,

    /// <summary>An ideograph.</summary>
    Ideograph,

    /// <summary>A leading Hangul jamo.</summary>
    LeadingJamo,

    /// <summary>A vowel Hangul jamo.</summary>
    VowelJamo,

    /// <summary>A trailing Hangul jamo.</summary>
    TrailingJamo,

    /// <summary>A regional indicator, two of which make a flag.</summary>
    RegionalIndicator,

    /// <summary>Opening punctuation of East Asian width, which rule LB30 leaves out.</summary>
    WideOpen,

    /// <summary>An ideograph that is an unassigned pictograph, which rule LB30b keeps with a skin tone.</summary>
    UnassignedPictograph,
}
