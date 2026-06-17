// ============================================================================
// FloorManagerTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for FloorManager floor progression and state tracking.
// ============================================================================

using NUnit.Framework;
using System.Collections.Generic;
using LastMetro.Core;
using LastMetro.Events;
using LastMetro.Foundation;

namespace LastMetro.Tests
{
    [TestFixture]
    public class FloorManagerTests
    {
        private FloorManager _floorManager;
        private float _mockTime;

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
            _mockTime = 0f;
            _floorManager = new FloorManager(() => _mockTime);
        }

        // ----------------------------------------------------------------
        // TC-01: Initial state
        // ----------------------------------------------------------------

        [Test]
        public void InitialState_NotInitialized()
        {
            Assert.IsFalse(_floorManager.IsInitialized);
            Assert.AreEqual(0, _floorManager.CurrentFloor);
            Assert.AreEqual(RunResult.InProgress, _floorManager.Result);
        }

        // ----------------------------------------------------------------
        // TC-02: Initialize with config
        // ----------------------------------------------------------------

        [Test]
        public void Initialize_SetsUpFloors()
        {
            var config = RunConfig.CreateStandard();
            _floorManager.Initialize(config);

            Assert.IsTrue(_floorManager.IsInitialized);
            Assert.AreEqual(0, _floorManager.CurrentFloor);
            Assert.AreEqual(10, _floorManager.TotalFloors);
        }

        [Test]
        public void Initialize_NullConfig_Throws()
        {
            Assert.Throws<System.ArgumentNullException>(() =>
                _floorManager.Initialize((RunConfig)null));
        }

        [Test]
        public void Initialize_InvalidConfig_Throws()
        {
            var config = new RunConfig { MaxFloors = -1 };
            Assert.Throws<System.ArgumentException>(() =>
                _floorManager.Initialize(config));
        }

        // ----------------------------------------------------------------
        // TC-03: First floor is visited
        // ----------------------------------------------------------------

        [Test]
        public void Initialize_FirstFloorVisited()
        {
            _floorManager.Initialize(RunConfig.CreateStandard());

            var state = _floorManager.CurrentFloorState;
            Assert.IsNotNull(state);
            Assert.IsTrue(state.IsVisited);
            Assert.AreEqual(0, state.Index);
        }

        // ----------------------------------------------------------------
        // TC-04: CompleteFloor advances
        // ----------------------------------------------------------------

        [Test]
        public void CompleteFloor_AdvancesToNext()
        {
            _floorManager.Initialize(RunConfig.CreateStandard());

            Assert.IsTrue(_floorManager.CompleteFloor());
            Assert.AreEqual(1, _floorManager.CurrentFloor);
        }

        [Test]
        public void CompleteFloor_NotInitialized_ReturnsFalse()
        {
            Assert.IsFalse(_floorManager.CompleteFloor());
        }

        // ----------------------------------------------------------------
        // TC-05: CompleteFloor publishes events
        // ----------------------------------------------------------------

        [Test]
        public void CompleteFloor_PublishesTransitionEvents()
        {
            var events = new List<object>();
            EventBus.Subscribe<FloorTransitionStartedEvent>(e => events.Add(e));
            EventBus.Subscribe<FloorChangedEvent>(e => events.Add(e));
            EventBus.Subscribe<FloorTransitionCompletedEvent>(e => events.Add(e));

            _floorManager.Initialize(RunConfig.CreateStandard());
            events.Clear(); // Clear init event

            _floorManager.CompleteFloor();

            Assert.IsTrue(events.Exists(e => e is FloorTransitionStartedEvent));
            Assert.IsTrue(events.Exists(e => e is FloorChangedEvent));
            Assert.IsTrue(events.Exists(e => e is FloorTransitionCompletedEvent));
        }

        // ----------------------------------------------------------------
        // TC-06: CompleteFloor records time
        // ----------------------------------------------------------------

        [Test]
        public void CompleteFloor_RecordsTimeSpent()
        {
            _floorManager.Initialize(RunConfig.CreateStandard());

            _mockTime = 5f;
            _floorManager.CompleteFloor();

            var floor0 = _floorManager.GetFloorState(0);
            Assert.AreEqual(5f, floor0.TimeSpent, 0.1f);
        }

        // ----------------------------------------------------------------
        // TC-07: Last floor completes run
        // ----------------------------------------------------------------

        [Test]
        public void CompleteFloor_LastFloor_SetsCompleted()
        {
            var floors = new List<FloorConfig>
            {
                FloorConfig.CreateNormal(0),
                FloorConfig.CreateNormal(1)
            };
            _floorManager.Initialize(floors);

            _floorManager.CompleteFloor(); // Floor 0 → 1
            Assert.IsFalse(_floorManager.CompleteFloor()); // Floor 1 is last
            Assert.AreEqual(RunResult.Completed, _floorManager.Result);
        }

        // ----------------------------------------------------------------
        // TC-08: FailRun
        // ----------------------------------------------------------------

        [Test]
        public void FailRun_SetsFailedResult()
        {
            _floorManager.Initialize(RunConfig.CreateStandard());
            _floorManager.FailRun();

            Assert.AreEqual(RunResult.Failed, _floorManager.Result);
        }

        [Test]
        public void FailRun_NotInitialized_NoOp()
        {
            _floorManager.FailRun();
            Assert.AreEqual(RunResult.InProgress, _floorManager.Result);
        }

        // ----------------------------------------------------------------
        // TC-09: AbandonRun
        // ----------------------------------------------------------------

        [Test]
        public void AbandonRun_SetsAbandonedResult()
        {
            _floorManager.Initialize(RunConfig.CreateStandard());
            _floorManager.AbandonRun();

            Assert.AreEqual(RunResult.Abandoned, _floorManager.Result);
        }

        // ----------------------------------------------------------------
        // TC-10: CompleteObjective
        // ----------------------------------------------------------------

        [Test]
        public void CompleteObjective_MarksCompleted()
        {
            _floorManager.Initialize(RunConfig.CreateStandard());

            Assert.IsTrue(_floorManager.CompleteObjective());
            Assert.IsTrue(_floorManager.CurrentFloorState.ObjectiveCompleted);
        }

        [Test]
        public void CompleteObjective_AlreadyCompleted_ReturnsFalse()
        {
            _floorManager.Initialize(RunConfig.CreateStandard());
            _floorManager.CompleteObjective();

            Assert.IsFalse(_floorManager.CompleteObjective());
        }

        [Test]
        public void CompleteObjective_PublishesEvent()
        {
            FloorObjectiveChangedEvent received = default;
            EventBus.Subscribe<FloorObjectiveChangedEvent>(e => received = e);

            _floorManager.Initialize(RunConfig.CreateStandard());
            _floorManager.CompleteObjective();

            Assert.AreEqual(0, received.FloorIndex);
            Assert.IsTrue(received.IsCompleted);
        }

        // ----------------------------------------------------------------
        // TC-11: RecordAnomalyFound / RecordPuzzleSolved
        // ----------------------------------------------------------------

        [Test]
        public void RecordAnomalyFound_IncrementsCount()
        {
            _floorManager.Initialize(RunConfig.CreateStandard());
            _floorManager.RecordAnomalyFound();
            _floorManager.RecordAnomalyFound();

            Assert.AreEqual(2, _floorManager.CurrentFloorState.AnomaliesFound);
        }

        [Test]
        public void RecordPuzzleSolved_IncrementsCount()
        {
            _floorManager.Initialize(RunConfig.CreateStandard());
            _floorManager.RecordPuzzleSolved();

            Assert.AreEqual(1, _floorManager.CurrentFloorState.PuzzlesSolved);
        }

        // ----------------------------------------------------------------
        // TC-12: HasNextFloor
        // ----------------------------------------------------------------

        [Test]
        public void HasNextFloor_StandardMode()
        {
            var floors = new List<FloorConfig>
            {
                FloorConfig.CreateNormal(0),
                FloorConfig.CreateNormal(1)
            };
            _floorManager.Initialize(floors);

            Assert.IsTrue(_floorManager.HasNextFloor);
            _floorManager.CompleteFloor();
            Assert.IsFalse(_floorManager.HasNextFloor);
        }

        // ----------------------------------------------------------------
        // TC-13: IsCheckpoint
        // ----------------------------------------------------------------

        [Test]
        public void IsCheckpoint_CheckpointFloor_ReturnsTrue()
        {
            var floors = new List<FloorConfig>
            {
                new FloorConfig { FloorIndex = 0, IsCheckpoint = true }
            };
            _floorManager.Initialize(floors);

            Assert.IsTrue(_floorManager.IsCheckpoint);
        }

        [Test]
        public void IsCheckpoint_NormalFloor_ReturnsFalse()
        {
            var floors = new List<FloorConfig>
            {
                new FloorConfig { FloorIndex = 0, IsCheckpoint = false }
            };
            _floorManager.Initialize(floors);

            Assert.IsFalse(_floorManager.IsCheckpoint);
        }

        // ----------------------------------------------------------------
        // TC-14: GetFloorConfig / GetFloorState
        // ----------------------------------------------------------------

        [Test]
        public void GetFloorConfig_ValidIndex_ReturnsConfig()
        {
            _floorManager.Initialize(RunConfig.CreateStandard());

            var config = _floorManager.GetFloorConfig(0);
            Assert.IsNotNull(config);
            Assert.AreEqual(0, config.FloorIndex);
        }

        [Test]
        public void GetFloorConfig_InvalidIndex_ReturnsNull()
        {
            _floorManager.Initialize(RunConfig.CreateStandard());
            Assert.IsNull(_floorManager.GetFloorConfig(-1));
            Assert.IsNull(_floorManager.GetFloorConfig(999));
        }

        // ----------------------------------------------------------------
        // TC-15: GetProgress
        // ----------------------------------------------------------------

        [Test]
        public void GetProgress_ReturnsCorrectValue()
        {
            var floors = new List<FloorConfig>
            {
                FloorConfig.CreateNormal(0),
                FloorConfig.CreateNormal(1),
                FloorConfig.CreateNormal(2),
                FloorConfig.CreateNormal(3)
            };
            _floorManager.Initialize(floors);

            Assert.AreEqual(0f, _floorManager.GetProgress(), 0.01f);

            _floorManager.CompleteFloor();
            Assert.AreEqual(0.25f, _floorManager.GetProgress(), 0.01f);
        }

        // ----------------------------------------------------------------
        // TC-16: Custom floor configs
        // ----------------------------------------------------------------

        [Test]
        public void Initialize_CustomFloors_UsesProvided()
        {
            var customFloors = new List<FloorConfig>
            {
                FloorConfig.CreateSafe(0),
                FloorConfig.CreateAnomaly(1),
                FloorConfig.CreateBoss(2)
            };

            _floorManager.Initialize(customFloors);

            Assert.AreEqual(3, _floorManager.TotalFloors);
            Assert.AreEqual(FloorType.Safe, _floorManager.GetFloorConfig(0).Type);
            Assert.AreEqual(FloorType.Anomaly, _floorManager.GetFloorConfig(1).Type);
            Assert.AreEqual(FloorType.Boss, _floorManager.GetFloorConfig(2).Type);
        }

        [Test]
        public void Initialize_EmptyCustomFloors_Throws()
        {
            Assert.Throws<System.ArgumentException>(() =>
                _floorManager.Initialize(new List<FloorConfig>()));
        }

        // ----------------------------------------------------------------
        // TC-17: CompleteFloor after fail returns false
        // ----------------------------------------------------------------

        [Test]
        public void CompleteFloor_AfterFail_ReturnsFalse()
        {
            _floorManager.Initialize(RunConfig.CreateStandard());
            _floorManager.FailRun();

            Assert.IsFalse(_floorManager.CompleteFloor());
        }

        // ----------------------------------------------------------------
        // TC-18: GetTotalElapsedTime
        // ----------------------------------------------------------------

        [Test]
        public void GetTotalElapsedTime_SumsAllFloors()
        {
            _floorManager.Initialize(RunConfig.CreateStandard());

            _mockTime = 5f;
            _floorManager.CompleteFloor();

            _mockTime = 12f;
            float total = _floorManager.GetTotalElapsedTime();

            Assert.AreEqual(12f, total, 0.1f);
        }

        // ----------------------------------------------------------------
        // TC-19: GetVisitedFloorCount
        // ----------------------------------------------------------------

        [Test]
        public void GetVisitedFloorCount_CountsVisited()
        {
            _floorManager.Initialize(RunConfig.CreateStandard());

            Assert.AreEqual(1, _floorManager.GetVisitedFloorCount());

            _floorManager.CompleteFloor();
            Assert.AreEqual(2, _floorManager.GetVisitedFloorCount());
        }

        // ----------------------------------------------------------------
        // TC-20: Reset
        // ----------------------------------------------------------------

        [Test]
        public void Reset_ClearsAllState()
        {
            _floorManager.Initialize(RunConfig.CreateStandard());
            _floorManager.CompleteFloor();

            _floorManager.Reset();

            Assert.IsFalse(_floorManager.IsInitialized);
            Assert.AreEqual(0, _floorManager.CurrentFloor);
            Assert.AreEqual(RunResult.InProgress, _floorManager.Result);
        }

        // ----------------------------------------------------------------
        // TC-21: Boss floor is always last
        // ----------------------------------------------------------------

        [Test]
        public void GenerateFloors_LastFloorIsBoss()
        {
            var config = RunConfig.CreateStandard();
            _floorManager.Initialize(config);

            var lastFloor = _floorManager.GetFloorConfig(config.MaxFloors - 1);
            Assert.AreEqual(FloorType.Boss, lastFloor.Type);
        }

        // ----------------------------------------------------------------
        // TC-22: Safe floors at intervals
        // ----------------------------------------------------------------

        [Test]
        public void GenerateFloors_SafeFloorsAtIntervals()
        {
            var config = new RunConfig
            {
                MaxFloors = 10,
                SafeFloorInterval = 3,
                AnomalyFloorChance = 0f, // No random anomaly floors
                StartingSanity = 100f,
                DifficultyMultiplier = 1f,
                CheckpointSaveEnabled = true
            };
            _floorManager.Initialize(config);

            // Floor 3 should be safe (index 3, interval 3)
            var floor3 = _floorManager.GetFloorConfig(3);
            Assert.AreEqual(FloorType.Safe, floor3.Type);
        }
    }
}
