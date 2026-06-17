// ============================================================================
// SaveData.cs — Last Metro Core
// ============================================================================
// Data structures for game save files.
// All data is [Serializable] for JSON serialization.
// ============================================================================

using System;
using System.Collections.Generic;

namespace LastMetro.Core
{
    /// <summary>
    /// Save format version for migration support.
    /// </summary>
    public static class SaveFormat
    {
        public const int CurrentVersion = 1;
    }

    /// <summary>
    /// Root save data container. One per save slot.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public int FormatVersion = SaveFormat.CurrentVersion;
        public string SlotId;
        public long SaveTimestamp; // Unix timestamp
        public RunSaveData CurrentRun;
        public PersistentSaveData Persistent;
        public StatisticsSaveData Statistics;
    }

    /// <summary>
    /// Current run state (roguelike run in progress).
    /// </summary>
    [Serializable]
    public class RunSaveData
    {
        public bool HasActiveRun;
        public int Floor;
        public float ElapsedTime;
        public int Score;
        public int AnomaliesDetected;
        public int PuzzlesSolved;
        public int Deaths;
        public float Sanity;
        public string StationSeed;
        public List<string> InventoryItems = new List<string>();
        public List<string> UnlockedRules = new List<string>();
    }

    /// <summary>
    /// Persistent data that survives across runs (meta-progression).
    /// </summary>
    [Serializable]
    public class PersistentSaveData
    {
        public int TotalRuns;
        public int BestFloor;
        public int BestScore;
        public int TotalAnomaliesDetected;
        public int TotalPuzzlesSolved;
        public List<string> UnlockedEntities = new List<string>();
        public List<string> UnlockedStations = new List<string>();
        public List<string> SeenEvents = new List<string>();
        public string LastPlayedSlotId;
    }

    /// <summary>
    /// Gameplay statistics for the summary screen.
    /// </summary>
    [Serializable]
    public class StatisticsSaveData
    {
        public float TotalPlayTime;
        public int TotalDeaths;
        public int TotalItemsCollected;
        public int TotalRulesTriggered;
        public float HighestTerrorLevel;
        public float LowestSanity;
        public Dictionary<string, int> EntityEncounters = new Dictionary<string, int>();
        public Dictionary<string, int> StationVisits = new Dictionary<string, int>();
    }

    /// <summary>
    /// Result of a save/load operation.
    /// </summary>
    public enum SaveResult
    {
        Success,
        SlotEmpty,
        Corrupted,
        VersionMismatch,
        Error
    }

    /// <summary>
    /// Save slot info for the UI.
    /// </summary>
    [Serializable]
    public class SaveSlotInfo
    {
        public string SlotId;
        public bool HasData;
        public long SaveTimestamp;
        public int Floor;
        public int Score;
        public int TotalRuns;
        public int FormatVersion;
    }
}
