namespace StyleViolations
{
    /// <summary>Breaks IDE0161 (block-scoped namespace), IDE0040 (missing private) and IDE1006 (field without the underscore).</summary>
    public sealed class Violations
    {
        /// <summary>A private field with no access modifier and no underscore.</summary>
        int count;

        /// <summary>Gets the count.</summary>
        public int Count => count;
    }
}
