// ============================================================================
// SaveMigrationTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for SaveMigrator (ADR-0002 version migration).
// Covers: TC-01 through TC-07 per story-004-version-migration.md
// Tests migration via SaveManager integration (no direct Newtonsoft dependency).
// Run via Unity Test Runner (EditMode).
// ============================================================================

using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using LastMetro.Events;
using LastMetro.Foundation;

namespace LastMetro.Tests
{
    [TestFixture]
    public class SaveMigrationTests
    {
        private string _testDir;
        private GameObject _go;
        private SaveManager _manager;

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
            _testDir = Path.Combine(Path.GetTempPath(), "LastMetroMigrate_" + Guid.NewGuid().ToString("N"));

            typeof(SaveManager)
                .GetField("_saveDirectory", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)
                ?.SetValue(null, _testDir);

            _go = new GameObject("MigrationTest");
            _manager = _go.AddComponent<SaveManager>();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.ClearAll();
            if (_go != null) UnityEngine.Object.DestroyImmediate(_go);

            typeof(SaveManager)
                .GetField("_saveDirectory", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)
                ?.SetValue(null, null);

            if (Directory.Exists(_testDir))
                Directory.Delete(_testDir, true);
        }

        // ----------------------------------------------------------------
        // TC-01: V1 → V2 migration — load V1 data, verify upgraded
        // ----------------------------------------------------------------

        [Test]
        public void MigrateToLatest_V1Data_UpgradesToCurrentVersion()
        {
            // Write V1 JSON (no 'version' field) directly to file
            string filePath = Path.Combine(_testDir, "progression.json");
            Directory.CreateDirectory(_testDir);
            string v1Json = "{\"stats\":{\"totalRuns\":5,\"totalDeaths\":3},\"unlocks\":{\"visitedStations\":[1,2]}}";
            File.WriteAllText(filePath, v1Json);

            // Load through SaveManager — triggers migration
            var loaded = _manager.Load<ProgressionData>(SaveDataType.Progression);

            Assert.IsNotNull(loaded, "V1 data should be loadable after migration");
            Assert.AreEqual(5, loaded.Stats.TotalRuns);
            Assert.AreEqual(3, loaded.Stats.TotalDeaths);
            Assert.AreEqual(2, loaded.Unlocks.VisitedStations.Count);
        }

        // ----------------------------------------------------------------
        // TC-02: Forward version check — save version > current → rejected
        // ----------------------------------------------------------------

        [Test]
        public void MigrateToLatest_FutureVersion_ReturnsNull()
        {
            string filePath = Path.Combine(_testDir, "settings.json");
            Directory.CreateDirectory(_testDir);
            // Write JSON with version=999 (far future)
            string futureJson = "{\"version\":999,\"language\":\"zh-CN\"}";
            File.WriteAllText(filePath, futureJson);

            LogAssert.Expect(LogType.Error, new Regex("Version conflict"));
            var loaded = _manager.Load<SettingsData>(SaveDataType.Settings);

            Assert.IsNull(loaded, "Future version save should be rejected (returns null)");
        }

        // ----------------------------------------------------------------
        // TC-03: Already at latest version — no change needed
        // ----------------------------------------------------------------

        [Test]
        public void MigrateToLatest_AlreadyLatest_LoadsDirectly()
        {
            // Save with current version (normal save flow)
            var data = new SettingsData { Language = "en-US" };
            _manager.Save(SaveDataType.Settings, data);

            var loaded = _manager.Load<SettingsData>(SaveDataType.Settings);

            Assert.IsNotNull(loaded);
            Assert.AreEqual("en-US", loaded.Language);
        }

        // ----------------------------------------------------------------
        // TC-04: Migration operates at JObject level (verified indirectly)
        // If migration worked through SaveManager, it used JObject internally.
        // ----------------------------------------------------------------

        [Test]
        public void MigrateToLatest_WorksWithoutStrongType_Integration()
        {
            string filePath = Path.Combine(_testDir, "progression.json");
            Directory.CreateDirectory(_testDir);
            // V1 JSON with fields not matching the class exactly
            string v1Json = "{\"stats\":{\"totalRuns\":42}}";
            File.WriteAllText(filePath, v1Json);

            var loaded = _manager.Load<ProgressionData>(SaveDataType.Progression);

            Assert.IsNotNull(loaded);
            Assert.AreEqual(42, loaded.Stats.TotalRuns);
        }

        // ----------------------------------------------------------------
        // TC-05: Multi-step migration — V1 through chain to current
        // With CurrentVersion=2, V1 goes through MigrateV1ToV2.
        // ----------------------------------------------------------------

        [Test]
        public void MigrateToLatest_V1ToCurrent_ChainPreservesData()
        {
            string filePath = Path.Combine(_testDir, "progression.json");
            Directory.CreateDirectory(_testDir);
            string v1Json = "{\"stats\":{\"totalRuns\":7,\"stationsVisited\":3}}";
            File.WriteAllText(filePath, v1Json);

            var loaded = _manager.Load<ProgressionData>(SaveDataType.Progression);

            Assert.IsNotNull(loaded);
            Assert.AreEqual(7, loaded.Stats.TotalRuns, "Original data preserved through chain");
            Assert.AreEqual(3, loaded.Stats.StationsVisited);

            // After migration, file should be re-written with version field
            string updatedJson = File.ReadAllText(filePath);
            Assert.IsTrue(updatedJson.Contains("\"version\""),
                "Migrated file should contain version field");
        }

        // ----------------------------------------------------------------
        // TC-06: Version > current — reject and warn (integration)
        // ----------------------------------------------------------------

        [Test]
        public void MigrateToLatest_FutureVersion_LogsError()
        {
            string filePath = Path.Combine(_testDir, "settings.json");
            Directory.CreateDirectory(_testDir);
            File.WriteAllText(filePath, "{\"version\":999}");

            LogAssert.Expect(LogType.Error, new Regex("Version conflict"));
            var loaded = _manager.Load<SettingsData>(SaveDataType.Settings);

            Assert.IsNull(loaded);
        }

        // ----------------------------------------------------------------
        // TC-07: Version < current — execute migration chain
        // ----------------------------------------------------------------

        [Test]
        public void MigrateToLatest_V1NoVersionField_TreatedAsV1_Migrated()
        {
            string filePath = Path.Combine(_testDir, "settings.json");
            Directory.CreateDirectory(_testDir);
            // No version field — defaults to V1
            string noVersionJson = "{\"language\":\"ja-JP\"}";
            File.WriteAllText(filePath, noVersionJson);

            var loaded = _manager.Load<SettingsData>(SaveDataType.Settings);

            Assert.IsNotNull(loaded, "V1 data without version field should be migrated and loaded");
            Assert.AreEqual("ja-JP", loaded.Language);
        }

        // ----------------------------------------------------------------
        // Additional: SaveVersionException type check
        // ----------------------------------------------------------------

        [Test]
        public void SaveVersionException_InheritsFromException()
        {
            var ex = new SaveVersionException("test");
            Assert.IsInstanceOf<System.Exception>(ex);
            Assert.AreEqual("test", ex.Message);
        }

        // ----------------------------------------------------------------
        // Additional: Migration re-writes file with version
        // ----------------------------------------------------------------

        [Test]
        public void MigrateToLatest_V1Data_FileUpdatedWithVersion()
        {
            string filePath = Path.Combine(_testDir, "progression.json");
            Directory.CreateDirectory(_testDir);
            File.WriteAllText(filePath, "{\"stats\":{\"totalRuns\":1}}");

            _manager.Load<ProgressionData>(SaveDataType.Progression);

            string updated = File.ReadAllText(filePath);
            Assert.IsTrue(updated.Contains("\"version\""),
                "File should be re-written with version field after migration");
        }
    }
}
