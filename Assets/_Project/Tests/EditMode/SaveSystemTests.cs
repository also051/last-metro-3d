// ============================================================================
// SaveSystemTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Integration tests for the complete save system pipeline.
// Covers: TC-01 through TC-06 per story-006-save-tests.md
// Tests all subsystems working together: Serializer + AtomicWrite + Manager.
// Run via Unity Test Runner (EditMode).
// ============================================================================

using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using LastMetro.Foundation;
using LastMetro.Events;

namespace LastMetro.Tests
{
    [TestFixture]
    public class SaveSystemTests
    {
        private string _testDir;
        private GameObject _go;
        private SaveManager _manager;

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();

            _testDir = Path.Combine(Path.GetTempPath(), "LastMetroIntegration_" + Guid.NewGuid().ToString("N"));

            typeof(SaveManager)
                .GetField("_saveDirectory", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)
                ?.SetValue(null, _testDir);

            _go = new GameObject("SaveSystemTest");
            _manager = _go.AddComponent<SaveManager>();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.ClearAll();

            if (_go != null)
                UnityEngine.Object.DestroyImmediate(_go);

            typeof(SaveManager)
                .GetField("_saveDirectory", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)
                ?.SetValue(null, null);

            if (Directory.Exists(_testDir))
                Directory.Delete(_testDir, true);
        }

        // ----------------------------------------------------------------
        // TC-01: Complete save/load cycle with real file I/O
        // ----------------------------------------------------------------

        [Test]
        public void EndToEnd_SaveThenLoad_DataPreserved()
        {
            var data = new SaveData
            {
                Settings = new SettingsData
                {
                    Audio = new LastMetro.Foundation.AudioSettings { MasterVolume = 0.7f },
                    Language = "en-US"
                },
                Progression = new ProgressionData
                {
                    Stats = new RunStats
                    {
                        TotalRuns = 15,
                        TotalDeaths = 10,
                        TotalVictories = 5
                    }
                }
            };

            _manager.Save(SaveDataType.Settings, data.Settings);
            _manager.Save(SaveDataType.Progression, data.Progression);

            var loadedSettings = _manager.Load<SettingsData>(SaveDataType.Settings);
            var loadedProgression = _manager.Load<ProgressionData>(SaveDataType.Progression);

            Assert.IsNotNull(loadedSettings);
            Assert.AreEqual(0.7f, loadedSettings.Audio.MasterVolume, 0.001f);
            Assert.AreEqual("en-US", loadedSettings.Language);

            Assert.IsNotNull(loadedProgression);
            Assert.AreEqual(15, loadedProgression.Stats.TotalRuns);
            Assert.AreEqual(5, loadedProgression.Stats.TotalVictories);
        }

        // ----------------------------------------------------------------
        // TC-02: Atomic write integration — .tmp → verify → replace → .bak
        // ----------------------------------------------------------------

        [Test]
        public void EndToEnd_AtomicWrite_FilesCorrect()
        {
            var data = new SettingsData { Language = "zh-CN" };

            // First save
            _manager.Save(SaveDataType.Settings, data);

            string filePath = Path.Combine(_testDir, "settings.json");
            string bakPath = filePath + ".bak";
            string tmpPath = filePath + ".tmp";

            Assert.IsTrue(File.Exists(filePath), "Main file should exist");
            Assert.IsFalse(File.Exists(tmpPath), ".tmp should be cleaned up");
            Assert.IsFalse(File.Exists(bakPath), ".bak should not exist after first save");

            // Second save — .bak created
            data.Language = "en-US";
            _manager.Save(SaveDataType.Settings, data);

            Assert.IsTrue(File.Exists(bakPath), ".bak should exist after second save");
            string bakContent = File.ReadAllText(bakPath);
            Assert.IsTrue(bakContent.Contains("zh-CN"), ".bak should contain first version");
        }

        // ----------------------------------------------------------------
        // TC-03: Version migration integration — load V1 → migrate → save V2
        // ----------------------------------------------------------------

        [Test]
        public void EndToEnd_VersionMigration_V1MigratedToCurrent()
        {
            // Manually write a V1 save file (no version field)
            string filePath = Path.Combine(_testDir, "progression.json");
            Directory.CreateDirectory(_testDir);
            string v1Json = "{\"stats\":{\"totalRuns\":3,\"totalDeaths\":2},\"unlocks\":{\"visitedStations\":[1,2]}}";
            File.WriteAllText(filePath, v1Json);

            // Load — should trigger migration
            var loaded = _manager.Load<ProgressionData>(SaveDataType.Progression);

            Assert.IsNotNull(loaded, "Should load V1 data after migration");
            Assert.AreEqual(3, loaded.Stats.TotalRuns);
            Assert.AreEqual(2, loaded.Stats.TotalDeaths);

            // File should be re-written with current version
            string updatedJson = File.ReadAllText(filePath);
            Assert.IsTrue(updatedJson.Contains("\"version\""),
                "Migrated file should contain version field");
        }

        // ----------------------------------------------------------------
        // TC-04: EventBus integration — events published correctly
        // ----------------------------------------------------------------

        [Test]
        public void EndToEnd_Events_PublishedCorrectly()
        {
            int saveEvents = 0;
            int loadEvents = 0;

            EventBus.Subscribe<SaveCompletedEvent>(_ => saveEvents++);
            EventBus.Subscribe<LoadCompletedEvent>(_ => loadEvents++);

            _manager.Save(SaveDataType.Settings, new SettingsData());
            _manager.Save(SaveDataType.Progression, new ProgressionData());

            Assert.AreEqual(2, saveEvents, "Two SaveCompletedEvents should fire");

            _manager.Load<SettingsData>(SaveDataType.Settings);
            _manager.Load<ProgressionData>(SaveDataType.Progression);

            Assert.AreEqual(2, loadEvents, "Two LoadCompletedEvents should fire");
        }

        // ----------------------------------------------------------------
        // TC-05: Error handling — corrupt file → .bak recovery → success
        // ----------------------------------------------------------------

        [Test]
        public void EndToEnd_CorruptPrimary_BackupRecovery()
        {
            // Save valid data
            var data = new SettingsData { Language = "zh-CN" };
            _manager.Save(SaveDataType.Settings, data);

            // Save again to create .bak
            data.Language = "en-US";
            _manager.Save(SaveDataType.Settings, data);

            // Corrupt the primary file
            string filePath = Path.Combine(_testDir, "settings.json");
            File.WriteAllText(filePath, "{ CORRUPT JSON !!! }");

            // Load — should fall back to .bak
            var loaded = _manager.Load<SettingsData>(SaveDataType.Settings);

            Assert.IsNotNull(loaded, "Should recover from backup");
            Assert.AreEqual("zh-CN", loaded.Language,
                "Recovered data should be from .bak (first save)");
        }

        // ----------------------------------------------------------------
        // TC-06: All SaveDataType values — Settings, Progression, KeyBindings
        // ----------------------------------------------------------------

        [Test]
        public void EndToEnd_AllDataTypes_SaveLoadCorrectly()
        {
            // Settings
            var settings = new SettingsData { Language = "ja-JP" };
            _manager.Save(SaveDataType.Settings, settings);
            var loadedSettings = _manager.Load<SettingsData>(SaveDataType.Settings);
            Assert.AreEqual("ja-JP", loadedSettings.Language);

            // Progression
            var progression = new ProgressionData();
            progression.Stats.TotalRuns = 99;
            _manager.Save(SaveDataType.Progression, progression);
            var loadedProgression = _manager.Load<ProgressionData>(SaveDataType.Progression);
            Assert.AreEqual(99, loadedProgression.Stats.TotalRuns);

            // KeyBindings
            var keybindings = new ControlSettings
            {
                KeyBindings = new System.Collections.Generic.Dictionary<string, string>
                {
                    ["Jump"] = "Space",
                    ["Crouch"] = "LeftCtrl"
                }
            };
            _manager.Save(SaveDataType.KeyBindings, keybindings);
            var loadedKeys = _manager.Load<ControlSettings>(SaveDataType.KeyBindings);
            Assert.IsTrue(loadedKeys.KeyBindings.ContainsKey("jump") || loadedKeys.KeyBindings.ContainsKey("Jump"), "Jump key should exist");
            var jumpKey = loadedKeys.KeyBindings.ContainsKey("jump") ? "jump" : "Jump";
            Assert.AreEqual("Space", loadedKeys.KeyBindings[jumpKey]);
        }

        // ----------------------------------------------------------------
        // Edge case: End-to-end — corrupt primary + no .bak → returns null
        // ----------------------------------------------------------------

        [Test]
        public void EndToEnd_CorruptPrimaryNoBackup_ReturnsNull()
        {
            string filePath = Path.Combine(_testDir, "settings.json");
            Directory.CreateDirectory(_testDir);
            File.WriteAllText(filePath, "NOT VALID JSON");

            LogAssert.Expect(LogType.Error, new Regex("Both primary and backup"));
            var loaded = _manager.Load<SettingsData>(SaveDataType.Settings);

            Assert.IsNull(loaded, "Should return null when both primary and backup fail");
        }

        // ----------------------------------------------------------------
        // Edge case: Delete save removes both file and backup
        // ----------------------------------------------------------------

        [Test]
        public void EndToEnd_DeleteSave_RemovesAllFiles()
        {
            _manager.Save(SaveDataType.Settings, new SettingsData());
            _manager.Save(SaveDataType.Settings, new SettingsData());

            Assert.IsTrue(_manager.HasSave(SaveDataType.Settings));

            _manager.DeleteSave(SaveDataType.Settings);

            Assert.IsFalse(_manager.HasSave(SaveDataType.Settings));
            Assert.IsFalse(File.Exists(Path.Combine(_testDir, "settings.json.bak")),
                ".bak should also be deleted");
        }

        // ----------------------------------------------------------------
        // Edge case: Multiple data types don't interfere
        // ----------------------------------------------------------------

        [Test]
        public void EndToEnd_MultipleTypes_Isolated()
        {
            var settings = new SettingsData { Language = "zh-CN" };
            var progression = new ProgressionData();
            progression.Stats.TotalRuns = 42;

            _manager.Save(SaveDataType.Settings, settings);
            _manager.Save(SaveDataType.Progression, progression);

            // Load each independently
            var loadedSettings = _manager.Load<SettingsData>(SaveDataType.Settings);
            var loadedProgression = _manager.Load<ProgressionData>(SaveDataType.Progression);

            Assert.AreEqual("zh-CN", loadedSettings.Language);
            Assert.AreEqual(42, loadedProgression.Stats.TotalRuns);
            Assert.IsTrue(_manager.HasSave(SaveDataType.Settings));
            Assert.IsTrue(_manager.HasSave(SaveDataType.Progression));
            Assert.IsFalse(_manager.HasSave(SaveDataType.KeyBindings));
        }
    }
}
