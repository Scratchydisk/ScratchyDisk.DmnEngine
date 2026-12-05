using ScratchyDisk.DmnEngine.Feel.Libraries;

namespace ScratchyDisk.DmnEngine.Engine.Execution.Context
{
    /// <summary>
    /// Execution configuration options
    /// </summary>
    public class DmnExecutionContextOptions : IDmnExecutionContextOptions
    {
        /// <summary>
        /// Flag whether to record snapshots of variables and results during the execution (false by default).
        /// This option can be used for execution tracking/audit and/or debugging
        /// </summary>
        public bool RecordSnapshots { get; set; } = false;
        /// <summary>
        /// Flag whether to evaluate the table rules in parallel (true by default).
        /// This option can be used for performance tuning.
        /// </summary>
        public bool EvaluateTableRulesInParallel { get; set; } = true;
        /// <summary>
        /// Flag whether to evaluate the table outputs for positive rules in parallel (false by default).
        /// This option can be used for performance tuning.
        /// </summary>
        public bool EvaluateTableOutputsInParallel { get; set; } = false;

        /// <summary>
        /// Scope of the parsed expression cache (Cache parsed expressions for definition cross contexts by default)
        /// </summary>
        public ParsedExpressionCacheScopeEnum ParsedExpressionCacheScope { get; set; } = ParsedExpressionCacheScopeEnum.Definition;

        /// <summary>
        /// Flag whether to propagate input parameter values to expression alias variables (true by default).
        /// When a DMN file uses different names in DRD input data vs. decision table expressions
        /// (common in Camunda exports), this ensures the values flow through correctly.
        /// </summary>
        public bool ResolveInputAliases { get; set; } = true;

        /// <summary>
        /// DMN 1.6 error handling mode (lenient by default).
        /// </summary>
        public DmnErrorHandlingMode ErrorHandlingMode { get; set; } = DmnErrorHandlingMode.Lenient;

        /// <summary>
        /// Host implementations for DMN 1.7 FEEL library imports. Libraries are
        /// matched by the namespace on the import.
        /// </summary>
        public FeelLibraryRegistry FeelLibraries { get; } = new FeelLibraryRegistry();
    }
}