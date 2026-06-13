// ============================================================================
// SaveDataClasses.cs — Last Metro Foundation
// ============================================================================
// Save data classes for the three save file types.
// Uses [JsonProperty] for forward compatibility, DefaultValueHandling.Include.
// ADR-0002: Save System — Data Classes.
// ============================================================================

using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace LastMetro.Foundation
{
    // ====================================================================
    // SaveData — Root container for all save data
    // ====================================================================

    [Serializable]
    public class SaveData
    {
        [JsonProperty("version")]
        public int Version { get; set; } = SaveConstants.CurrentVersion;

        [JsonProperty("settings")]
        public SettingsData Settings { get; set; } = new();

        [JsonProperty("progression")]
        public ProgressionData Progression { get; set; } = new();
    }

    // ====================================================================
    // SettingsData — Audio, video, controls, language
    // ====================================================================

    [Serializable]
    public class SettingsData
    {
        // --- Audio ---
        [JsonProperty("audio")]
        public AudioSettings Audio { get; set; } = new();

        // --- Video ---
        [JsonProperty("video")]
        public VideoSettings Video { get; set; } = new();

        // --- Controls ---
        [JsonProperty("controls")]
        public ControlSettings Controls { get; set; } = new();

        // --- Language ---
        [JsonProperty("language")]
        public string Language { get; set; } = "zh-CN";
    }

    [Serializable]
    public class AudioSettings
    {
        [JsonProperty("masterVolume")]
        public float MasterVolume { get; set; } = 1.0f;

        [JsonProperty("musicVolume")]
        public float MusicVolume { get; set; } = 0.8f;

        [JsonProperty("sfxVolume")]
        public float SfxVolume { get; set; } = 1.0f;

        [JsonProperty("voiceVolume")]
        public float VoiceVolume { get; set; } = 1.0f;
    }

    [Serializable]
    public class VideoSettings
    {
        [JsonProperty("resolution")]
        public string Resolution { get; set; } = "1920x1080";

        [JsonProperty("fullscreen")]
        public bool Fullscreen { get; set; } = true;

        [JsonProperty("qualityLevel")]
        public int QualityLevel { get; set; } = 2;

        [JsonProperty("vsync")]
        public bool VSync { get; set; } = true;

        [JsonProperty("brightness")]
        public float Brightness { get; set; } = 1.0f;
    }

    [Serializable]
    public class ControlSettings
    {
        [JsonProperty("mouseSensitivity")]
        public float MouseSensitivity { get; set; } = 1.0f;

        [JsonProperty("invertY")]
        public bool InvertY { get; set; } = false;

        [JsonProperty("keyBindings")]
        public Dictionary<string, string> KeyBindings { get; set; } = new();
    }

    // ====================================================================
    // ProgressionData — Stats, unlocks, achievements
    // ====================================================================

    [Serializable]
    public class ProgressionData
    {
        [JsonProperty("stats")]
        public RunStats Stats { get; set; } = new();

        [JsonProperty("unlocks")]
        public UnlocksData Unlocks { get; set; } = new();

        [JsonProperty("achievements")]
        public List<string> Achievements { get; set; } = new();

        [JsonProperty("lastPlayedTimestamp")]
        public string LastPlayedTimestamp { get; set; } = "";
    }

    [Serializable]
    public class RunStats
    {
        [JsonProperty("totalRuns")]
        public int TotalRuns { get; set; } = 0;

        [JsonProperty("totalDeaths")]
        public int TotalDeaths { get; set; } = 0;

        [JsonProperty("totalVictories")]
        public int TotalVictories { get; set; } = 0;

        [JsonProperty("totalPlayTimeSeconds")]
        public float TotalPlayTimeSeconds { get; set; } = 0f;

        [JsonProperty("longestSurvivalSeconds")]
        public float LongestSurvivalSeconds { get; set; } = 0f;

        [JsonProperty("stationsVisited")]
        public int StationsVisited { get; set; } = 0;

        [JsonProperty("anomaliesDetected")]
        public int AnomaliesDetected { get; set; } = 0;

        [JsonProperty("rulesFollowed")]
        public int RulesFollowed { get; set; } = 0;

        [JsonProperty("rulesBroken")]
        public int RulesBroken { get; set; } = 0;

        [JsonProperty("entitiesEncountered")]
        public int EntitiesEncountered { get; set; } = 0;
    }

    [Serializable]
    public class UnlocksData
    {
        [JsonProperty("visitedStations")]
        public List<int> VisitedStations { get; set; } = new();

        [JsonProperty("unlockedAnomalyTypes")]
        public List<int> UnlockedAnomalyTypes { get; set; } = new();

        [JsonProperty("seenEntities")]
        public List<int> SeenEntities { get; set; } = new();

        [JsonProperty("completedObjectives")]
        public List<string> CompletedObjectives { get; set; } = new();
    }
}
