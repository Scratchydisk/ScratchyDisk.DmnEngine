using System;
using System.Collections.Generic;
using System.IO;
using ScratchyDisk.DmnEngine.Feel.Libraries;
using ScratchyDisk.DmnEngine.Parser;
using ScratchyDisk.DmnEngine.Parser.Dto;

namespace ScratchyDisk.DmnEngine.Engine.Definition
{
    /// <summary>
    /// Resolves DMN imports whose import type is the FEEL language namespace into
    /// FEEL library declarations (DMN 1.7 section 6.3.3 and section 10.3.5).
    /// </summary>
    internal static class FeelLibraryImportResolver
    {
        public static IReadOnlyList<FeelLibraryImport> Resolve(DmnModel source, DmnModelSet models)
        {
            if (source?.Imports == null || source.Imports.Count == 0)
                return Array.Empty<FeelLibraryImport>();

            var result = new List<FeelLibraryImport>();
            foreach (var import in source.Imports)
            {
                if (!FeelLibraryImport.IsFeelImportType(import.ImportType)) continue;

                var library = Load(source, import, models);
                if (library != null
                    && !string.IsNullOrWhiteSpace(import.Namespace)
                    && !string.Equals(library.Namespace, import.Namespace.Trim(), StringComparison.Ordinal))
                {
                    throw new DmnParserException(
                        $"FEEL library '{import.LocationPath ?? import.Namespace}' declares namespace " +
                        $"'{library.Namespace}' but the import uses '{import.Namespace}'.");
                }

                result.Add(new FeelLibraryImport(
                    import.Name, import.Namespace, import.ImportType, import.LocationPath, library));
            }
            return result;
        }

        private static FeelLibrary Load(DmnModel source, Import import, DmnModelSet models)
        {
            if (!string.IsNullOrWhiteSpace(import.LocationPath))
            {
                var path = import.LocationPath;
                if (!Path.IsPathRooted(path) && !string.IsNullOrWhiteSpace(source.SourcePath))
                {
                    var directory = Path.GetDirectoryName(source.SourcePath);
                    if (!string.IsNullOrWhiteSpace(directory))
                        path = Path.Combine(directory, path);
                }

                if (File.Exists(path))
                {
                    try
                    {
                        return FeelLibraryParser.ParseFile(path);
                    }
                    catch (Exception exception)
                    {
                        throw new DmnParserException(
                            $"Failed to parse FEEL library '{path}': {exception.Message}", exception);
                    }
                }
            }

            if (models != null && models.TryLoadFeelLibraryByNamespace(import.Namespace, out var library))
                return library;

            return null;
        }
    }
}
