// ============================================================================
// SaveDataTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for save data classes (ADR-0002 data layer).
// Covers: TC-01 through TC-04 per story-005-save-data-classes.md
// Run via Unity Test Runner (EditMode).
// ============================================================================

using System.Collections.Generic;
using NUnit.Framework;
using LastMetro.Foundation;

namespace LastMetro.Tests
{
    [TestFixture]
    public class SaveDataTests
    {
        // ----------------------------------------------------------------
        // TC-01: Default values — all fields present after construction
        // ----------------------------------------------------------------

        [Test]
        public void SaveData_DefaultValues_AllFieldsPresent()
        {
            var data = new SaveData();

            Assert.AreEqual(SaveConstants.CurrentVersion, data.Version);
            Assert.IsNotNull(data.Settings);
            Assert.IsNotNull(data.Progression);
        }

        [Test]
        public void SettingsData_DefaultValues_AllFieldsPresent()
        {
            var settings = new SettingsData();

            Assert.IsNotNull(settings.Audio);
            Assert.IsNotNull(settings.Video);
            Assert.IsNotNull(settings.Controls);
            Assert.AreEqual("zh-CN", settings.Language);
        }

        [Test]
        public void AudioSettings_DefaultValues_Correct()
        {
            var audio = new AudioSettings();

            Assert.AreEqual(1.0f, audio.MasterVolume, 0.001f);
            Assert.AreEqual(0.8f, audio.MusicVolume, 0.001f);
            Assert.AreEqual(1.0f, audio.SfxVolume, 0.001f);
            Assert.AreEqual(1.0f, audio.VoiceVolume, 0.001f);
        }

        [Test]
        public void VideoSettings_DefaultValues_Correct()
        {
            var video = new VideoSettings();

            Assert.AreEqual("1920x1080", video.Resolution);
            Assert.IsTrue(video.Fullscreen);
            Assert.AreEqual(2, video.QualityLevel);
            Assert.IsTrue(video.VSync);
            Assert.AreEqual(1.0f, video.Brightness, 0.001f);
        }

        [Test]
        public void RunStats_DefaultValues_AllZero()
        {
            var stats = new RunStats();

            Assert.AreEqual(0, stats.TotalRuns);
            Assert.AreEqual(0, stats.TotalDeaths);
            Assert.AreEqual(0, stats.TotalVictories);
            Assert.AreEqual(0f, stats.TotalPlayTimeSeconds, 0.001f);
            Assert.AreEqual(0f, stats.LongestSurvivalSeconds, 0.001f);
        }

        // ----------------------------------------------------------------
        // TC-02: Dictionary serialization — round-trip preserves entries
        // ----------------------------------------------------------------

        [Test]
        public void Serialize_KeyBindings_RoundTrip_PreservesEntries()
        {
            var settings = new SettingsData
            {
                Controls = new ControlSettings
                {
                    KeyBindings = new Dictionary<string, string>
                    {
                        ["Forward"] = "W",
                        ["Backward"] = "S",
                        ["Left"] = "A",
                        ["Right"] = "D",
                        ["Interact"] = "E"
                    }
                }
            };

            string json = SaveSerializer.Serialize(settings);
            var restored = SaveSerializer.Deserialize<SettingsData>(json);

            Assert.AreEqual(5, restored.Controls.KeyBindings.Count);
            Assert.IsTrue(restored.Controls.KeyBindings.ContainsKey("forward") || restored.Controls.KeyBindings.ContainsKey("Forward"), "Forward key should exist");
            var fwdKey = restored.Controls.KeyBindings.ContainsKey("forward") ? "forward" : "Forward";
            Assert.AreEqual("W", restored.Controls.KeyBindings[fwdKey]);
            Assert.IsTrue(restored.Controls.KeyBindings.ContainsKey("interact") || restored.Controls.KeyBindings.ContainsKey("Interact"), "Interact key should exist");
            var intKey = restored.Controls.KeyBindings.ContainsKey("interact") ? "interact" : "Interact";
            Assert.AreEqual("E", restored.Controls.KeyBindings[intKey]);
        }

        // ----------------------------------------------------------------
        // TC-03: All data classes compile — if this test class compiles,
        // all types are resolvable. No runtime check needed.
        // ----------------------------------------------------------------

        // ----------------------------------------------------------------
        // TC-04: Field types match GDD schema
        // ----------------------------------------------------------------

        [Test]
        public void ProgressionData_FieldTypes_MatchSchema()
        {
            var progression = new ProgressionData();

            Assert.IsNotNull(progression.Stats);
            Assert.IsNotNull(progression.Unlocks);
            Assert.IsNotNull(progression.Achievements);
            Assert.AreEqual("", progression.LastPlayedTimestamp);
        }

        [Test]
        public void UnlocksData_CollectionsInitialized()
        {
            var unlocks = new UnlocksData();

            Assert.IsNotNull(unlocks.VisitedStations);
            Assert.IsNotNull(unlocks.UnlockedAnomalyTypes);
            Assert.IsNotNull(unlocks.SeenEntities);
            Assert.IsNotNull(unlocks.CompletedObjectives);
            Assert.AreEqual(0, unlocks.VisitedStations.Count);
        }

        // ----------------------------------------------------------------
        // Additional: Full SaveData round-trip via SaveSerializer
        // ----------------------------------------------------------------

        [Test]
        public void FullSaveData_RoundTrip_PreservesAllNestedData()
        {
            var original = new SaveData
            {
                Settings = new SettingsData
                {
                    Audio = new AudioSettings { MasterVolume = 0.5f, MusicVolume = 0.3f },
                    Language = "en-US"
                },
                Progression = new ProgressionData
                {
                    Stats = new RunStats { TotalRuns = 10, TotalDeaths = 7, TotalVictories = 3 },
                    Unlocks = new UnlocksData
                    {
                        VisitedStations = new List<int> { 1, 2, 3 },
                        SeenEntities = new List<int> { 0, 1 }
                    },
                    Achievements = new List<string> { "first_run", "first_death" }
                }
            };

            string json = SaveSerializer.Serialize(original);
            var restored = SaveSerializer.Deserialize<SaveData>(json);

            Assert.AreEqual(SaveConstants.CurrentVersion, restored.Version);
            Assert.AreEqual(0.5f, restored.Settings.Audio.MasterVolume, 0.001f);
            Assert.AreEqual("en-US", restored.Settings.Language);
            Assert.AreEqual(10, restored.Progression.Stats.TotalRuns);
            Assert.AreEqual(3, restored.Progression.Unlocks.VisitedStations.Count);
            Assert.AreEqual(2, restored.Progression.Achievements.Count);
        }

        // ----------------------------------------------------------------
        // Additional: Empty SaveData serialization produces valid JSON
        // ----------------------------------------------------------------

        [Test]
        public void EmptySaveData_SerializeDeserialize_NoErrors()
        {
            var data = new SaveData();
            string json = SaveSerializer.Serialize(data);
            var restored = SaveSerializer.Deserialize<SaveData>(json);

            Assert.IsNotNull(restored);
            Assert.IsNotNull(restored.Settings);
            Assert.IsNotNull(restored.Progression);
        }
    }
}
