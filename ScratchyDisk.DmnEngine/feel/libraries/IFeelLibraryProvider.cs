using System.Collections.Generic;

namespace ScratchyDisk.DmnEngine.Feel.Libraries
{
    /// <summary>
    /// A host plugin that supplies FEEL library declarations and implementations.
    /// Implementations are discovered from an assembly by <see cref="FeelLibraryLoader"/>.
    /// </summary>
    public interface IFeelLibraryProvider
    {
        /// <summary>
        /// Returns the libraries this provider supplies. Implementations should
        /// attach delegates to the declarations they return.
        /// </summary>
        IEnumerable<FeelLibrary> GetLibraries();
    }
}
