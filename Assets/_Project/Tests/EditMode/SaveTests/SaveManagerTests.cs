// ============================================================================
// SaveManagerTests.cs — Last Metro Tests
// ============================================================================
// Tests for SaveManager: slot management, save/load, CRC validation,
// auto-save, slot info, and version migration.
// ============================================================================

using System;
using NUnit.Framework;
using LastMetro.Core;

namespace LastMetro.Tests.EditMode.SaveTests
{
    [TestFixture]
    public class SaveManagerTests
    {
        private MockSaveAdapter _adapter;
        private SaveManager _manager;

        [SetUp]
        public void SetUp()
        {
            _adapter = new MockSaveAdapter();
            _manager = new SaveManager(_adapter);
        }

        // ── Initial state ────────────────────────────────────────────

        [Test]
        public void CurrentData_NullInitially()
        {
            Assert.IsNull(_manager.CurrentData);
        }

        [Test]
        public void HasSave_FalseForEmptySlot()
        {
            Assert.IsFalse(_manager.HasSave("slot_1"));
        }

        [Test]
        public void Constructor_NullAdapter_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new SaveManager(null));
        }

        // ── Save ─────────────────────────────────────────────────────

        [Test]
        public void Save_CreatesDataIfNoneLoaded()
        {
            var result = _manager.Save("slot_1");

            Assert.AreEqual(SaveResult.Success, result);
            Assert.IsNotNull(_manager.CurrentData);
            Assert.AreEqual("slot_1", _manager.CurrentData.SlotId);
        }

        [Test]
        public void Save_SetsTimestamp()
        {
            _manager.Save("slot_1");
            Assert.Greater(_manager.CurrentData.SaveTimestamp, 0);
        }

        [Test]
        public void Save_WritesToAdapter()
        {
            _manager.Save("slot_1");
            Assert.AreEqual(1, _adapter.SaveCount);
            Assert.IsTrue(_adapter.HasKey("save_slot_1"));
        }

        [Test]
        public void Save_ExistingData_Persists()
        {
            var data = _manager.CreateNewSaveData("slot_1");
            data.CurrentRun.Floor = 5;
            data.CurrentRun.Score = 1000;
            _manager.SetCurrentData(data);

            _manager.Save("slot_1");

            // Load in new manager
            var manager2 = new SaveManager(_adapter);
            var result = manager2.Load("slot_1");

            Assert.AreEqual(SaveResult.Success, result);
            Assert.AreEqual(5, manager2.CurrentData.CurrentRun.Floor);
            Assert.AreEqual(1000, manager2.CurrentData.CurrentRun.Score);
        }

        // ── Load ─────────────────────────────────────────────────────

        [Test]
        public void Load_EmptySlot_ReturnsSlotEmpty()
        {
            var result = _manager.Load("slot_1");
            Assert.AreEqual(SaveResult.SlotEmpty, result);
        }

        [Test]
        public void Load_ValidData_ReturnsSuccess()
        {
            _manager.Save("slot_1");
            var manager2 = new SaveManager(_adapter);
            var result = manager2.Load("slot_1");

            Assert.AreEqual(SaveResult.Success, result);
            Assert.IsNotNull(manager2.CurrentData);
        }

        [Test]
        public void Load_CorruptedCRC_ReturnsCorrupted()
        {
            // Manually corrupt the payload
            _manager.Save("slot_1");
            string key = "save_slot_1";
            string payload = _adapter.Load(key);
            // Tamper with the CRC
            _adapter.Save(key, "XXXXX|" + payload.Substring(payload.IndexOf('|') + 1));

            var manager2 = new SaveManager(_adapter);
            var result = manager2.Load("slot_1");

            Assert.AreEqual(SaveResult.Corrupted, result);
        }

        [Test]
        public void Load_NoSeparator_ReturnsCorrupted()
        {
            _adapter.Save("save_slot_1", "noseparator");
            var result = _manager.Load("slot_1");
            Assert.AreEqual(SaveResult.Corrupted, result);
        }

        [Test]
        public void Load_InvalidJson_ReturnsCorrupted()
        {
            // Valid CRC for invalid JSON
            string json = "not valid json";
            unchecked
            {
                uint hash = 2166136261;
                foreach (char c in json)
                {
                    hash ^= c;
                    hash *= 16777619;
                }
                string crc = hash.ToString("X8");
                _adapter.Save("save_slot_1", crc + "|" + json);
            }

            var result = _manager.Load("slot_1");
            // JsonUtility returns null for invalid JSON
            Assert.AreEqual(SaveResult.Corrupted, result);
        }

        // ── Auto-save ────────────────────────────────────────────────

        [Test]
        public void AutoSave_SavesToAutoSaveSlot()
        {
            _manager.AutoSave();
            Assert.IsTrue(_manager.HasSave(SaveManager.AutoSaveSlotId));
        }

        [Test]
        public void LoadAutoSave_LoadsFromAutoSaveSlot()
        {
            _manager.AutoSave();
            var manager2 = new SaveManager(_adapter);
            var result = manager2.LoadAutoSave();

            Assert.AreEqual(SaveResult.Success, result);
        }

        // ── Delete ───────────────────────────────────────────────────

        [Test]
        public void DeleteSlot_RemovesSlot()
        {
            _manager.Save("slot_1");
            _manager.DeleteSlot("slot_1");
            Assert.IsFalse(_manager.HasSave("slot_1"));
        }

        [Test]
        public void DeleteAll_RemovesAllSlots()
        {
            _manager.Save("slot_1");
            _manager.Save("slot_2");
            _manager.AutoSave();
            _manager.DeleteAll();

            Assert.IsFalse(_manager.HasSave("slot_1"));
            Assert.IsFalse(_manager.HasSave("slot_2"));
            Assert.IsFalse(_manager.HasSave(SaveManager.AutoSaveSlotId));
        }

        [Test]
        public void DeleteAll_ClearsCurrentData()
        {
            _manager.Save("slot_1");
            _manager.DeleteAll();
            Assert.IsNull(_manager.CurrentData);
        }

        // ── Slot info ────────────────────────────────────────────────

        [Test]
        public void GetSlotInfo_EmptySlot_ReturnsNoData()
        {
            var info = _manager.GetSlotInfo("slot_1");
            Assert.IsFalse(info.HasData);
            Assert.AreEqual("slot_1", info.SlotId);
        }

        [Test]
        public void GetSlotInfo_WithData_ReturnsInfo()
        {
            var data = _manager.CreateNewSaveData("slot_1");
            data.CurrentRun.Floor = 3;
            data.CurrentRun.Score = 500;
            data.Persistent.TotalRuns = 7;
            _manager.SetCurrentData(data);
            _manager.Save("slot_1");

            var info = _manager.GetSlotInfo("slot_1");
            Assert.IsTrue(info.HasData);
            Assert.AreEqual(3, info.Floor);
            Assert.AreEqual(500, info.Score);
            Assert.AreEqual(7, info.TotalRuns);
        }

        // ── Slot ID helper ───────────────────────────────────────────

        [Test]
        public void GetSlotId_ValidIndex_ReturnsCorrectId()
        {
            Assert.AreEqual("slot_1", SaveManager.GetSlotId(1));
            Assert.AreEqual("slot_2", SaveManager.GetSlotId(2));
            Assert.AreEqual("slot_3", SaveManager.GetSlotId(3));
        }

        [Test]
        public void GetSlotId_InvalidIndex_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SaveManager.GetSlotId(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => SaveManager.GetSlotId(4));
        }

        // ── New save data ────────────────────────────────────────────

        [Test]
        public void CreateNewSaveData_HasCorrectDefaults()
        {
            var data = _manager.CreateNewSaveData("slot_1");
            Assert.AreEqual(SaveFormat.CurrentVersion, data.FormatVersion);
            Assert.AreEqual("slot_1", data.SlotId);
            Assert.IsNotNull(data.CurrentRun);
            Assert.IsNotNull(data.Persistent);
            Assert.IsNotNull(data.Statistics);
        }

        // ── Version migration ────────────────────────────────────────

        [Test]
        public void Load_OldVersion_MigratesToCurrent()
        {
            // Create save with old version
            var data = _manager.CreateNewSaveData("slot_1");
            data.FormatVersion = 0; // Old version
            _manager.SetCurrentData(data);
            _manager.Save("slot_1");

            // Load — should migrate
            var manager2 = new SaveManager(_adapter);
            var result = manager2.Load("slot_1");

            Assert.AreEqual(SaveResult.Success, result);
            Assert.AreEqual(SaveFormat.CurrentVersion, manager2.CurrentData.FormatVersion);
        }

        // ── Roundtrip integrity ──────────────────────────────────────

        [Test]
        public void SaveLoad_Roundtrip_PreservesAllFields()
        {
            var data = _manager.CreateNewSaveData("slot_1");
            data.CurrentRun.HasActiveRun = true;
            data.CurrentRun.Floor = 10;
            data.CurrentRun.ElapsedTime = 1234.5f;
            data.CurrentRun.Score = 9999;
            data.CurrentRun.AnomaliesDetected = 5;
            data.CurrentRun.PuzzlesSolved = 3;
            data.CurrentRun.Deaths = 2;
            data.CurrentRun.Sanity = 67.5f;
            data.CurrentRun.StationSeed = "test_seed_123";
            data.CurrentRun.InventoryItems.Add("key_card");
            data.CurrentRun.InventoryItems.Add("flashlight");
            data.Persistent.TotalRuns = 15;
            data.Persistent.BestFloor = 8;
            data.Persistent.BestScore = 7500;
            data.Statistics.TotalPlayTime = 3600f;
            data.Statistics.TotalDeaths = 25;
            _manager.SetCurrentData(data);
            _manager.Save("slot_1");

            var manager2 = new SaveManager(_adapter);
            manager2.Load("slot_1");
            var loaded = manager2.CurrentData;

            Assert.IsTrue(loaded.CurrentRun.HasActiveRun);
            Assert.AreEqual(10, loaded.CurrentRun.Floor);
            Assert.AreEqual(1234.5f, loaded.CurrentRun.ElapsedTime, 0.01f);
            Assert.AreEqual(9999, loaded.CurrentRun.Score);
            Assert.AreEqual(5, loaded.CurrentRun.AnomaliesDetected);
            Assert.AreEqual(3, loaded.CurrentRun.PuzzlesSolved);
            Assert.AreEqual(2, loaded.CurrentRun.Deaths);
            Assert.AreEqual(67.5f, loaded.CurrentRun.Sanity, 0.01f);
            Assert.AreEqual("test_seed_123", loaded.CurrentRun.StationSeed);
            Assert.AreEqual(2, loaded.CurrentRun.InventoryItems.Count);
            Assert.AreEqual("key_card", loaded.CurrentRun.InventoryItems[0]);
            Assert.AreEqual(15, loaded.Persistent.TotalRuns);
            Assert.AreEqual(8, loaded.Persistent.BestFloor);
            Assert.AreEqual(7500, loaded.Persistent.BestScore);
            Assert.AreEqual(3600f, loaded.Statistics.TotalPlayTime, 0.01f);
            Assert.AreEqual(25, loaded.Statistics.TotalDeaths);
        }
    }
}
