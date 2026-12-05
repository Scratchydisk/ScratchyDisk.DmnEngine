using System;
using ScratchyDisk.DmnEngine.Feel;

namespace ScratchyDisk.DmnEngine.Parser
{
    /// <summary>
    /// Well-known DMN expression language identifiers.
    /// </summary>
    public static class DmnExpressionLanguage
    {
        /// <summary>
        /// DMN 1.6 B-FEEL dialect. Optional for Level 3 conformance and implemented
        /// by this engine for DMN 1.6.
        /// </summary>
        public const string BFeel = "https://www.omg.org/spec/DMN/20240513/B-FEEL/";
        /// <summary>
        /// ONNX external function language. Optional for Level 3 conformance and not implemented.
        /// </summary>
        public const string Onnx = "ONNX";
        /// <summary>
        /// True when the language is the exact DMN 1.6 B-FEEL URI.
        /// </summary>
        public static bool IsDmn16BFeel(string language)
        {
            return !string.IsNullOrWhiteSpace(language)
                   && string.Equals(language.Trim(), BFeel, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// True when the language identifies the B-FEEL dialect. The 1.6 URI is matched
        /// exactly; later DMN versions use the same suffix with a different (or no) date,
        /// so any URI ending in <c>/B-FEEL/</c> is recognised as well. This keeps a
        /// newer declaration from being silently treated as FEEL.
        /// </summary>
        public static bool IsBFeel(string language)
        {
            if (string.IsNullOrWhiteSpace(language)) return false;
            var value = language.Trim();
            if (string.Equals(value, BFeel, StringComparison.OrdinalIgnoreCase)) return true;
            return value.EndsWith("/B-FEEL/", StringComparison.OrdinalIgnoreCase)
                   && value.IndexOf("omg.org/spec/DMN", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// Maps an expressionLanguage value to the evaluator dialect. FEEL and an omitted
        /// language map to <see cref="FeelDialect.Feel"/>.
        /// </summary>
        public static FeelDialect Resolve(string language)
        {
            return IsBFeel(language) ? FeelDialect.BFeel : FeelDialect.Feel;
        }
    }
}
