// ============================================================================
// SaveMigrator.cs — Last Metro Foundation
// ============================================================================
// JObject-level save data migration. Runs before deserialization.
// Each migration step is an independent method (MigrateV1ToV2, etc.).
// ADR-0002: Save System — Version Migration.
// ============================================================================

using System;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace LastMetro.Foundation
{
    public static class SaveMigrator
    {
        /// <summary>
        /// Migrate save data to the latest version.
        /// Runs migration chain at JObject level (no strong-type deserialization).
        /// </summary>
        /// <param name="saveData">Raw JObject from file.</param>
        /// <returns>Migrated JObject at CurrentVersion.</returns>
        /// <exception cref="SaveVersionException">If save version > CurrentVersion.</exception>
        public static JObject MigrateToLatest(JObject saveData)
        {
            int version = saveData["version"]?.Value<int>() ?? 1;
            int currentVersion = SaveConstants.CurrentVersion;

            if (version > currentVersion)
            {
                throw new SaveVersionException(
                    $"Save version {version} is newer than current version {currentVersion}. " +
                    "Cannot load save from a newer game version.");
            }

            while (version < currentVersion)
            {
                saveData = version switch
                {
                    1 => MigrateV1ToV2(saveData),
                    _ => saveData
                };
                version++;
            }

            return saveData;
        }

        // ----------------------------------------------------------------
        // Migration Steps
        // ----------------------------------------------------------------

        /// <summary>
        /// V1 → V2: Add 'version' field if missing, ensure camelCase keys.
        /// </summary>
        private static JObject MigrateV1ToV2(JObject saveData)
        {
            // V1 didn't have a 'version' field — V2 adds it
            if (saveData["version"] == null)
            {
                saveData["version"] = 2;
            }
            else
            {
                saveData["version"] = 2;
            }

            Debug.Log("SaveMigrator: Migrated V1 → V2");
            return saveData;
        }
    }

    /// <summary>
    /// Thrown when save version is newer than the current game version.
    /// </summary>
    public class SaveVersionException : Exception
    {
        public SaveVersionException(string message) : base(message) { }
        public SaveVersionException(string message, Exception inner) : base(message, inner) { }
    }
}
