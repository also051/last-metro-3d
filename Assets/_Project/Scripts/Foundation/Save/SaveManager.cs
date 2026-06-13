// ============================================================================
// SaveManager.cs — Last Metro Foundation
// ============================================================================
// MonoBehaviour facade for save system. Manages save lifecycle.
// Uses SaveSerializer + AtomicWrite internally.
// Publishes SaveCompletedEvent / LoadCompletedEvent via EventBus.
// ADR-0002: Save System — Manager Layer.
// ============================================================================

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;
using LastMetro.Events;

namespace LastMetro.Foundation
{
    public class SaveManager : MonoBehaviour, ISaveSystem
    {
        private static readonly SemaphoreSlim _writeLock = new(1, 1);
        private static string _saveDirectory;

        /// <summary>
        /// Platform-compatible save directory.
        /// Windows: %APPDATA%/LastMetro/
        /// macOS/Linux: ~/.config/LastMetro/
        /// </summary>
        public static string SaveDirectory
        {
            get
            {
                if (_saveDirectory == null)
                {
                    _saveDirectory = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                        "LastMetro");
                }
                return _saveDirectory;
            }
        }

        private void Awake()
        {
            // Ensure save directory exists
            if (!Directory.Exists(SaveDirectory))
            {
                Directory.CreateDirectory(SaveDirectory);
            }
        }

        /// <inheritdoc/>
        public async Task SaveAsync<T>(SaveDataType type, T data) where T : class
        {
            Save(type, data);
        }

        /// <inheritdoc/>
        public async Task<T> LoadAsync<T>(SaveDataType type) where T : class
        {
            return Load<T>(type);
        }

        /// <summary>
        /// Synchronous save. Use in tests and non-async contexts.
        /// </summary>
        public void Save<T>(SaveDataType type, T data) where T : class
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            _writeLock.Wait();
            try
            {
                string filePath = GetFilePath(type);
                string json = SaveSerializer.Serialize(data);
                AtomicWrite.WriteToFile(filePath, json);

                EventBus.Publish(new SaveCompletedEvent(type));
            }
            finally
            {
                _writeLock.Release();
            }
        }

        /// <summary>
        /// Synchronous load. Returns default(T) if no save exists.
        /// </summary>
        public T Load<T>(SaveDataType type) where T : class
        {
            string filePath = GetFilePath(type);

            if (!File.Exists(filePath))
                return default;

            try
            {
                string json = File.ReadAllText(filePath);
                string migratedJson = MigrateJson(json, type);

                if (SaveSerializer.TryDeserialize<T>(migratedJson, out var data))
                {
                    if (migratedJson != json)
                        AtomicWrite.WriteToFile(filePath, migratedJson);

                    EventBus.Publish(new LoadCompletedEvent(type));
                    return data;
                }

                Debug.LogWarning($"SaveManager: Primary load failed for '{type}', attempting backup.");
                string backup = AtomicWrite.TryRecoverFromBackup(filePath);
                if (backup != null && SaveSerializer.TryDeserialize<T>(backup, out var backupData))
                {
                    EventBus.Publish(new LoadCompletedEvent(type));
                    return backupData;
                }

                Debug.LogError($"SaveManager: Both primary and backup load failed for '{type}'.");
                return default;
            }
            catch (SaveVersionException ex)
            {
                Debug.LogError($"SaveManager: Version conflict for '{type}': {ex.Message}");
                return default;
            }
            catch (Exception ex)
            {
                Debug.LogError($"SaveManager: Load failed for '{type}': {ex.Message}");
                return default;
            }
        }

        /// <inheritdoc/>
        public bool HasSave(SaveDataType type)
        {
            return File.Exists(GetFilePath(type));
        }

        /// <inheritdoc/>
        public void DeleteSave(SaveDataType type)
        {
            string filePath = GetFilePath(type);
            string bakPath = filePath + ".bak";

            TryDeleteFile(filePath);
            TryDeleteFile(bakPath);
        }

        private static string MigrateJson(string json, SaveDataType type)
        {
            try
            {
                var jObject = JObject.Parse(json);
                var migrated = SaveMigrator.MigrateToLatest(jObject);
                return migrated.ToString(Newtonsoft.Json.Formatting.Indented);
            }
            catch (SaveVersionException)
            {
                throw; // Re-throw version conflicts
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"SaveManager: Migration failed for '{type}': {ex.Message}");
                return json; // Return original if migration fails
            }
        }

        private static string GetFilePath(SaveDataType type)
        {
            return Path.Combine(SaveDirectory, $"{type.ToString().ToLowerInvariant()}.json");
        }

        private static void TryDeleteFile(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"SaveManager: Failed to delete '{path}': {ex.Message}");
            }
        }
    }
}
