// ============================================================================
// SaveManager.cs — Last Metro Core
// ============================================================================
// Manages save slots, auto-save, CRC validation, and format migration.
// Supports 3 manual save slots + 1 auto-save slot.
//
// Design:
//   - Slot-based: 3 manual + 1 auto
//   - CRC validation: detects corrupted saves
//   - Version migration: upgrades old save formats
//   - Events: publishes SaveCompletedEvent / LoadCompletedEvent
// ============================================================================

using System;
using LastMetro.Foundation;

namespace LastMetro.Core
{
    // ── Events ───────────────────────────────────────────────────────

    public readonly struct SaveCompletedEvent
    {
        public readonly string SlotId;
        public readonly SaveResult Result;

        public SaveCompletedEvent(string slotId, SaveResult result)
        {
            SlotId = slotId;
            Result = result;
        }
    }

    public readonly struct LoadCompletedEvent
    {
        public readonly string SlotId;
        public readonly SaveResult Result;

        public LoadCompletedEvent(string slotId, SaveResult result)
        {
            SlotId = slotId;
            Result = result;
        }
    }

    /// <summary>
    /// Manages save/load operations with multiple slots.
    /// </summary>
    public class SaveManager
    {
        public const int ManualSlotCount = 3;
        public const string AutoSaveSlotId = "autosave";

        private readonly ISaveAdapter _adapter;
        private SaveData _currentData;

        public SaveManager(ISaveAdapter adapter)
        {
            _adapter = adapter ?? throw new ArgumentNullException(nameof(adapter));
        }

        // ── Properties ───────────────────────────────────────────────

        /// <summary>
        /// Currently loaded save data (or null if none loaded).
        /// </summary>
        public SaveData CurrentData => _currentData;

        /// <summary>
        /// Check if a slot has data.
        /// </summary>
        public bool HasSave(string slotId)
        {
            return _adapter.HasKey(GetSlotKey(slotId));
        }

        // ── Save ─────────────────────────────────────────────────────

        /// <summary>
        /// Save current data to a slot.
        /// </summary>
        public SaveResult Save(string slotId)
        {
            if (_currentData == null)
            {
                _currentData = CreateNewSaveData(slotId);
            }

            _currentData.SlotId = slotId;
            _currentData.SaveTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            try
            {
                string json = UnityEngine.JsonUtility.ToJson(_currentData);
                string crc = ComputeCRC(json);
                string payload = crc + "|" + json;
                _adapter.Save(GetSlotKey(slotId), payload);

                EventBus.Publish(new SaveCompletedEvent(slotId, SaveResult.Success));
                return SaveResult.Success;
            }
            catch (Exception)
            {
                EventBus.Publish(new SaveCompletedEvent(slotId, SaveResult.Error));
                return SaveResult.Error;
            }
        }

        /// <summary>
        /// Save to auto-save slot.
        /// </summary>
        public SaveResult AutoSave()
        {
            return Save(AutoSaveSlotId);
        }

        // ── Load ─────────────────────────────────────────────────────

        /// <summary>
        /// Load save data from a slot.
        /// </summary>
        public SaveResult Load(string slotId)
        {
            string key = GetSlotKey(slotId);
            if (!_adapter.HasKey(key))
            {
                EventBus.Publish(new LoadCompletedEvent(slotId, SaveResult.SlotEmpty));
                return SaveResult.SlotEmpty;
            }

            string payload = _adapter.Load(key);
            if (string.IsNullOrEmpty(payload))
            {
                EventBus.Publish(new LoadCompletedEvent(slotId, SaveResult.SlotEmpty));
                return SaveResult.SlotEmpty;
            }

            // Split CRC and JSON
            int separatorIndex = payload.IndexOf('|');
            if (separatorIndex < 0)
            {
                EventBus.Publish(new LoadCompletedEvent(slotId, SaveResult.Corrupted));
                return SaveResult.Corrupted;
            }

            string storedCRC = payload.Substring(0, separatorIndex);
            string json = payload.Substring(separatorIndex + 1);

            // Validate CRC
            string computedCRC = ComputeCRC(json);
            if (storedCRC != computedCRC)
            {
                EventBus.Publish(new LoadCompletedEvent(slotId, SaveResult.Corrupted));
                return SaveResult.Corrupted;
            }

            // Deserialize
            try
            {
                var data = UnityEngine.JsonUtility.FromJson<SaveData>(json);
                if (data == null)
                {
                    EventBus.Publish(new LoadCompletedEvent(slotId, SaveResult.Corrupted));
                    return SaveResult.Corrupted;
                }

                // Version migration
                if (data.FormatVersion < SaveFormat.CurrentVersion)
                {
                    data = MigrateSave(data);
                }

                _currentData = data;
                EventBus.Publish(new LoadCompletedEvent(slotId, SaveResult.Success));
                return SaveResult.Success;
            }
            catch (Exception)
            {
                EventBus.Publish(new LoadCompletedEvent(slotId, SaveResult.Corrupted));
                return SaveResult.Corrupted;
            }
        }

        /// <summary>
        /// Load from auto-save slot.
        /// </summary>
        public SaveResult LoadAutoSave()
        {
            return Load(AutoSaveSlotId);
        }

        // ── Delete ───────────────────────────────────────────────────

        /// <summary>
        /// Delete a save slot.
        /// </summary>
        public void DeleteSlot(string slotId)
        {
            _adapter.Delete(GetSlotKey(slotId));
        }

        /// <summary>
        /// Delete all save data.
        /// </summary>
        public void DeleteAll()
        {
            for (int i = 1; i <= ManualSlotCount; i++)
                _adapter.Delete(GetSlotKey(GetSlotId(i)));
            _adapter.Delete(GetSlotKey(AutoSaveSlotId));
            _currentData = null;
        }

        // ── Slot info ────────────────────────────────────────────────

        /// <summary>
        /// Get slot info for UI display.
        /// </summary>
        public SaveSlotInfo GetSlotInfo(string slotId)
        {
            var info = new SaveSlotInfo { SlotId = slotId };

            if (!HasSave(slotId)) return info;

            string payload = _adapter.Load(GetSlotKey(slotId));
            if (string.IsNullOrEmpty(payload)) return info;

            int separatorIndex = payload.IndexOf('|');
            if (separatorIndex < 0) return info;

            string json = payload.Substring(separatorIndex + 1);
            try
            {
                var data = UnityEngine.JsonUtility.FromJson<SaveData>(json);
                if (data != null)
                {
                    info.HasData = true;
                    info.SaveTimestamp = data.SaveTimestamp;
                    info.FormatVersion = data.FormatVersion;
                    if (data.CurrentRun != null)
                    {
                        info.Floor = data.CurrentRun.Floor;
                        info.Score = data.CurrentRun.Score;
                    }
                    if (data.Persistent != null)
                    {
                        info.TotalRuns = data.Persistent.TotalRuns;
                    }
                }
            }
            catch (Exception) { }

            return info;
        }

        /// <summary>
        /// Get slot ID from index (1-based).
        /// </summary>
        public static string GetSlotId(int index)
        {
            if (index < 1 || index > ManualSlotCount)
                throw new ArgumentOutOfRangeException(nameof(index));
            return $"slot_{index}";
        }

        // ── New save data ────────────────────────────────────────────

        /// <summary>
        /// Create fresh save data for a new game.
        /// </summary>
        public SaveData CreateNewSaveData(string slotId)
        {
            return new SaveData
            {
                FormatVersion = SaveFormat.CurrentVersion,
                SlotId = slotId,
                CurrentRun = new RunSaveData(),
                Persistent = new PersistentSaveData(),
                Statistics = new StatisticsSaveData()
            };
        }

        /// <summary>
        /// Set the current data (e.g., before saving).
        /// </summary>
        public void SetCurrentData(SaveData data)
        {
            _currentData = data;
        }

        // ── Migration ────────────────────────────────────────────────

        private SaveData MigrateSave(SaveData data)
        {
            // Future: migrate from version N to N+1
            // For now, just update version
            data.FormatVersion = SaveFormat.CurrentVersion;
            return data;
        }

        // ── CRC ──────────────────────────────────────────────────────

        private static string ComputeCRC(string data)
        {
            // Simple hash for save validation (not cryptographic)
            unchecked
            {
                uint hash = 2166136261;
                for (int i = 0; i < data.Length; i++)
                {
                    hash ^= data[i];
                    hash *= 16777619;
                }
                return hash.ToString("X8");
            }
        }

        private static string GetSlotKey(string slotId)
        {
            return $"save_{slotId}";
        }
    }
}
