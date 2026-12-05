using System;
using System.Collections.Generic;
using System.Linq;

namespace ScratchyDisk.DmnEngine.Feel.Libraries
{
    /// <summary>
    /// Host-side registry of FEEL libraries and their platform-specific function
    /// implementations. Libraries are identified by namespace and name, as
    /// required by DMN 1.7 section 10.3.5.
    /// </summary>
    public sealed class FeelLibraryRegistry
    {
        private readonly Dictionary<string, FeelLibrary> libraries = new(StringComparer.Ordinal);

        /// <summary>
        /// Registers a library. Registering the same namespace and name twice
        /// replaces the earlier registration.
        /// </summary>
        public void Add(FeelLibrary library)
        {
            if (library == null) throw new ArgumentNullException(nameof(library));
            libraries[Key(library.Namespace, library.Name)] = library;
        }

        /// <summary>
        /// Finds a library by namespace and name.
        /// </summary>
        public FeelLibrary Get(string libraryNamespace, string name)
        {
            if (string.IsNullOrWhiteSpace(libraryNamespace)) return null;
            return libraries.TryGetValue(Key(libraryNamespace.Trim(), name?.Trim()), out var library)
                ? library
                : null;
        }

        /// <summary>
        /// Finds the only library registered for a namespace. Returns null when
        /// the namespace is unknown or when more than one library uses it.
        /// </summary>
        public FeelLibrary FindByNamespace(string libraryNamespace)
        {
            if (string.IsNullOrWhiteSpace(libraryNamespace)) return null;
            var matches = libraries.Values
                .Where(library => string.Equals(library.Namespace, libraryNamespace.Trim(),
                    StringComparison.Ordinal))
                .ToList();
            return matches.Count == 1 ? matches[0] : null;
        }

        /// <summary>
        /// All registered libraries.
        /// </summary>
        public IReadOnlyCollection<FeelLibrary> Libraries => libraries.Values.ToList();

        private static string Key(string libraryNamespace, string name) =>
            $"{libraryNamespace}\u001f{name}";
    }
}
