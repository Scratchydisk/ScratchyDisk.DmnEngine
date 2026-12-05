namespace ScratchyDisk.DmnEngine.Feel
{
    /// <summary>
    /// FEEL dialect selected for an expression.
    /// </summary>
    public enum FeelDialect
    {
        /// <summary>
        /// Standard FEEL.
        /// </summary>
        Feel = 0,
        /// <summary>
        /// DMN 1.6 B-FEEL dialect: two-valued boolean logic and typed defaults.
        /// </summary>
        BFeel = 1,
        /// <summary>
        /// DMN 1.7 Beta 1 B-FEEL dialect. Adds the clause 11.7 null-collection
        /// rules to the 1.6 dialect.
        /// </summary>
        BFeel17 = 2
    }

    /// <summary>
    /// Helpers for <see cref="FeelDialect"/>.
    /// </summary>
    public static class FeelDialectExtensions
    {
        /// <summary>
        /// True for either B-FEEL dialect.
        /// </summary>
        public static bool IsBFeel(this FeelDialect dialect) =>
            dialect is FeelDialect.BFeel or FeelDialect.BFeel17;
    }
}
