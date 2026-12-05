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
        BFeel = 1
    }
}
