using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace ScratchyDisk.DmnEngine.Feel.Libraries
{
    /// <summary>
    /// Loads FEEL libraries from a host assembly. Every public, concrete type that
    /// implements <see cref="IFeelLibraryProvider"/> is instantiated and asked for
    /// its libraries.
    /// </summary>
    public static class FeelLibraryLoader
    {
        public static IReadOnlyList<FeelLibrary> LoadFromAssembly(string assemblyPath)
        {
            if (string.IsNullOrWhiteSpace(assemblyPath))
                throw new ArgumentException("A FEEL library assembly path is required", nameof(assemblyPath));
            if (!File.Exists(assemblyPath))
                throw new FileNotFoundException($"FEEL library assembly not found: {assemblyPath}", assemblyPath);

            var assembly = Assembly.LoadFrom(Path.GetFullPath(assemblyPath));
            var providerType = typeof(IFeelLibraryProvider);
            var libraries = new List<FeelLibrary>();

            foreach (var type in assembly.GetTypes())
            {
                if (!type.IsClass || type.IsAbstract || !providerType.IsAssignableFrom(type)) continue;
                if (type.GetConstructor(Type.EmptyTypes) == null) continue;

                if (Activator.CreateInstance(type) is not IFeelLibraryProvider provider) continue;
                var provided = provider.GetLibraries();
                if (provided == null) continue;
                libraries.AddRange(provided.Where(library => library != null));
            }

            if (libraries.Count == 0)
            {
                throw new ArgumentException(
                    $"No {nameof(IFeelLibraryProvider)} implementations supplied a FEEL library in '{assemblyPath}'.",
                    nameof(assemblyPath));
            }

            return libraries;
        }
    }
}
