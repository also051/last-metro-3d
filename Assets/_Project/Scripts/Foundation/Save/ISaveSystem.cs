// ============================================================================
// ISaveSystem.cs — Last Metro Foundation
// ============================================================================
// Interface for save system abstraction. Enables testing and future
// replacements (cloud save, etc.).
// ADR-0002: Save System.
// ============================================================================

using System.Threading.Tasks;
using LastMetro.Events;

namespace LastMetro.Foundation
{
    public interface ISaveSystem
    {
        /// <summary>
        /// Save data to disk atomically.
        /// </summary>
        Task SaveAsync<T>(SaveDataType type, T data) where T : class;

        /// <summary>
        /// Load data from disk. Returns default(T) if no save exists.
        /// </summary>
        Task<T> LoadAsync<T>(SaveDataType type) where T : class;

        /// <summary>
        /// Check if a save file exists for the given type.
        /// </summary>
        bool HasSave(SaveDataType type);

        /// <summary>
        /// Delete a save file and its backup.
        /// </summary>
        void DeleteSave(SaveDataType type);
    }
}
