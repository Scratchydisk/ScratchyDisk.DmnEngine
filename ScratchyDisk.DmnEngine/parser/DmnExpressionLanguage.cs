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
        /// DMN 1.7 Beta 1 B-FEEL dialect URI for DMN models.
        /// </summary>
        public const string BFeel17 = "https://www.omg.org/spec/DMN/B-FEEL/";
        /// <summary>
        /// Versioned B-FEEL URI used when the language is embedded in another
        /// language such as BPMN. DMN models use <see cref="BFeel17"/>.
        /// </summary>
        public const string BFeel17Versioned = "https://www.omg.org/spec/DMN/B-FEEL/1.7";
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
        /// True when the language is the DMN 1.7 Beta 1 B-FEEL URI, in either the
        /// unversioned DMN form or the versioned embedding form.
        /// </summary>
        public static bool IsDmn17BFeel(string language)
        {
            if (string.IsNullOrWhiteSpace(language)) return false;
            var value = language.Trim();
            return string.Equals(value, BFeel17, StringComparison.OrdinalIgnoreCase)
                   || string.Equals(value, BFeel17Versioned, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// True when the language identifies the B-FEEL dialect. The 1.6 and 1.7 URIs
        /// are matched exactly; a later DMN version may use the same suffix with a
        /// different (or no) date, so any URI ending in <c>/B-FEEL/</c> is recognised
        /// as well. This keeps a newer declaration from being silently treated as FEEL.
        /// </summary>
        public static bool IsBFeel(string language)
        {
            if (string.IsNullOrWhiteSpace(language)) return false;
            var value = language.Trim();
            if (IsDmn16BFeel(value) || IsDmn17BFeel(value)) return true;
            return value.EndsWith("/B-FEEL/", StringComparison.OrdinalIgnoreCase)
                   && value.IndexOf("omg.org/spec/DMN", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// Maps an expressionLanguage value to the evaluator dialect. FEEL and an omitted
        /// language map to <see cref="FeelDialect.Feel"/>.
        /// </summary>
        public static FeelDialect Resolve(string language)
        {
            if (IsDmn16BFeel(language)) return FeelDialect.BFeel;
            if (IsDmn17BFeel(language)) return FeelDialect.BFeel17;
            return IsBFeel(language) ? FeelDialect.BFeel : FeelDialect.Feel;
        }
    }
}
