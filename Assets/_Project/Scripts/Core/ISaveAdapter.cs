// ============================================================================
// ISaveAdapter.cs — Last Metro Core
// ============================================================================
// Abstracts save/load persistence behind a testable interface.
// Production implementation uses PlayerPrefs or file system;
// tests use in-memory mocks.
// ============================================================================

using System;

namespace LastMetro.Core
{
    /// <summary>
    /// Adapter interface for save/load persistence.
    /// </summary>
    public interface ISaveAdapter
    {
        /// <summary>
        /// Save a string value under a key.
        /// </summary>
        void Save(string key, string value);

        /// <summary>
        /// Load a string value by key. Returns null if not found.
        /// </summary>
        string Load(string key);

        /// <summary>
        /// Check if a key exists.
        /// </summary>
        bool HasKey(string key);

        /// <summary>
        /// Delete a key.
        /// </summary>
        void Delete(string key);

        /// <summary>
        /// Delete all saved data.
        /// </summary>
        void DeleteAll();
    }
}
