using System;
using ScratchyDisk.DmnEngine.Feel.Libraries;

namespace ScratchyDisk.DmnEngine.Engine.Definition
{
    /// <summary>
    /// A DMN import whose import type is the FEEL language namespace. The import
    /// makes the functions of a FEEL library visible under the import alias
    /// (DMN 1.7 section 6.3.3 and section 10.3.5).
    /// </summary>
    public sealed class FeelLibraryImport
    {
        /// <summary>Import name used as the function prefix, or empty for the default namespace.</summary>
        public string Alias { get; }

        /// <summary>Namespace declared by the imported library.</summary>
        public string Namespace { get; }

        /// <summary>The importType value from the DMN import.</summary>
        public string ImportType { get; }

        /// <summary>Optional location of the library declaration file.</summary>
        public string Location { get; }

        /// <summary>
        /// Parsed library declaration, when a library file was available. The
        /// host registry can supply the implementation even when this is null.
        /// </summary>
        public FeelLibrary Library { get; }

        public FeelLibraryImport(string alias, string libraryNamespace, string importType,
            string location = null, FeelLibrary library = null)
        {
            Alias = alias?.Trim() ?? "";
            Namespace = libraryNamespace?.Trim() ?? "";
            ImportType = importType?.Trim() ?? "";
            Location = location;
            Library = library;
        }

        /// <summary>
        /// True when an importType identifies a FEEL library namespace. Accepts
        /// the unversioned 1.7 URI, the dated 1.6 URI and any OMG DMN URI ending
        /// in <c>/FEEL/</c>.
        /// </summary>
        public static bool IsFeelImportType(string importType)
        {
            if (string.IsNullOrWhiteSpace(importType)) return false;

            var value = importType.Trim();
            if (string.Equals(value, "https://www.omg.org/spec/DMN/FEEL/",
                    StringComparison.OrdinalIgnoreCase)) return true;
            if (string.Equals(value, "https://www.omg.org/spec/DMN/20240513/FEEL/",
                    StringComparison.OrdinalIgnoreCase)) return true;

            return value.EndsWith("/FEEL/", StringComparison.OrdinalIgnoreCase)
                   && value.IndexOf("omg.org/spec/DMN", StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
