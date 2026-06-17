// ============================================================================
// RunSessionTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for RunSession lifecycle and orchestration.
// ============================================================================

using NUnit.Framework;
using System.Collections.Generic;
using LastMetro.Core;
using LastMetro.Events;
using LastMetro.Foundation;

namespace LastMetro.Tests
{
    [TestFixture]
    public class RunSessionTests
    {
        private RunSession _session;
        private RunManager _runManager;
        private FloorManager _floorManager;
        private FloorTransitionController _transitionController;
        private DifficultyManager _difficultyManager;
        private SanitySystem _sanitySystem;
        private float _mockTime;

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
            _mockTime = 0f;

            _runManager = new RunManager(() => _mockTime);
            _floorManager = new FloorManager(() => _mockTime);
            _transitionController = new FloorTransitionController(_floorManager, () => _mockTime);
            _difficultyManager = new DifficultyManager();
            _sanitySystem = new SanitySystem(1);

            _session = new RunSession(
                _runManager, _floorManager, _transitionController,
                _difficultyManager, _sanitySystem);
        }

        // ----------------------------------------------------------------
        // TC-01: Initial state
        // ----------------------------------------------------------------

        [Test]
        public void InitialState_IsIdle()
        {
            Assert.AreEqual(RunSessionState.Idle, _session.State);
            Assert.IsFalse(_session.IsActive);
            Assert.IsFalse(_session.IsTransitioning);
        }

        // ----------------------------------------------------------------
        // TC-02: StartRun
        // ----------------------------------------------------------------

        [Test]
        public void StartRun_SetsActive()
        {
            Assert.IsTrue(_session.StartRun(RunConfig.CreateStandard()));
            Assert.AreEqual(RunSessionState.Active, _session.State);
            Assert.IsTrue(_session.IsActive);
        }

        [Test]
        public void StartRun_NullConfig_ReturnsFalse()
        {
            Assert.IsFalse(_session.StartRun(null));
        }

        [Test]
        public void StartRun_InvalidConfig_ReturnsFalse()
        {
            Assert.IsFalse(_session.StartRun(new RunConfig { MaxFloors = -1 }));
        }

        [Test]
        public void StartRun_SetsFloorManager()
        {
            _session.StartRun(RunConfig.CreateStandard());
            Assert.IsTrue(_floorManager.IsInitialized);
            Assert.AreEqual(0, _session.CurrentFloor);
        }

        [Test]
        public void StartRun_SetsDifficulty()
        {
            _session.StartRun(RunConfig.CreateStandard());
            Assert.AreEqual(0, _difficultyManager.CurrentFloor);
        }

        // ----------------------------------------------------------------
        // TC-03: StartRun publishes event
        // ----------------------------------------------------------------

        [Test]
        public void StartRun_PublishesSessionStartedEvent()
        {
            RunSessionStartedEvent received = default;
            EventBus.Subscribe<RunSessionStartedEvent>(e => received = e);

            _session.StartRun(RunConfig.CreateStandard());

            Assert.AreEqual(10, received.MaxFloors);
            Assert.IsFalse(received.InfiniteMode);
            Assert.AreEqual(100f, received.StartingSanity, 0.01f);
        }

        // ----------------------------------------------------------------
        // TC-04: CompleteFloor
        // ----------------------------------------------------------------

        [Test]
        public void CompleteFloor_StartsTransition()
        {
            _session.StartRun(RunConfig.CreateStandard());
            _runManager.BeginPlaying();

            Assert.IsTrue(_session.CompleteFloor());
            Assert.AreEqual(RunSessionState.Transitioning, _session.State);
        }

        [Test]
        public void CompleteFloor_NotActive_ReturnsFalse()
        {
            Assert.IsFalse(_session.CompleteFloor());
        }

        [Test]
        public void CompleteFloor_NotPlaying_ReturnsFalse()
        {
            _session.StartRun(RunConfig.CreateStandard());
            // Still in Loading phase, not Playing
            Assert.IsFalse(_session.CompleteFloor());
        }

        // ----------------------------------------------------------------
        // TC-05: CompleteFloor last floor ends run
        // ----------------------------------------------------------------

        [Test]
        public void CompleteFloor_LastFloor_EndsRun()
        {
            var config = new RunConfig
            {
                MaxFloors = 2,
                StartingSanity = 100f,
                SafeFloorInterval = 10,
                AnomalyFloorChance = 0f,
                DifficultyMultiplier = 1f,
                CheckpointSaveEnabled = true
            };
            _session.StartRun(config);

            _runManager.BeginPlaying();

            // Floor 0 → Floor 1 (transition)
            _session.CompleteFloor();
            Assert.AreEqual(RunSessionState.Transitioning, _session.State);

            // Tick through transition (fade out + fade in)
            _mockTime = 1.1f;
            _session.Tick();
            _mockTime = 2.2f;
            _session.Tick();

            // Now on floor 1, playing
            Assert.AreEqual(RunSessionState.Active, _session.State);

            // Floor 1 is last → completing ends the run
            _session.CompleteFloor();
            Assert.AreEqual(RunSessionState.Ended, _session.State);
            Assert.AreEqual(RunResult.Completed, _session.FinalResult);
        }

        // ----------------------------------------------------------------
        // TC-06: FailRun
        // ----------------------------------------------------------------

        [Test]
        public void FailRun_SetsFailedResult()
        {
            _session.StartRun(RunConfig.CreateStandard());
            _runManager.BeginPlaying();

            Assert.IsTrue(_session.FailRun());
            Assert.AreEqual(RunSessionState.Ended, _session.State);
            Assert.AreEqual(RunResult.Failed, _session.FinalResult);
        }

        [Test]
        public void FailRun_NotActive_ReturnsFalse()
        {
            Assert.IsFalse(_session.FailRun());
        }

        [Test]
        public void FailRun_NotPlaying_ReturnsFalse()
        {
            _session.StartRun(RunConfig.CreateStandard());
            Assert.IsFalse(_session.FailRun());
        }

        // ----------------------------------------------------------------
        // TC-07: AbandonRun
        // ----------------------------------------------------------------

        [Test]
        public void AbandonRun_SetsAbandonedResult()
        {
            _session.StartRun(RunConfig.CreateStandard());
            _runManager.BeginPlaying();

            Assert.IsTrue(_session.AbandonRun());
            Assert.AreEqual(RunSessionState.Ended, _session.State);
            Assert.AreEqual(RunResult.Abandoned, _session.FinalResult);
        }

        [Test]
        public void AbandonRun_DuringTransition_Works()
        {
            _session.StartRun(RunConfig.CreateStandard());
            _runManager.BeginPlaying();
            _session.CompleteFloor();

            Assert.IsTrue(_session.AbandonRun());
            Assert.AreEqual(RunResult.Abandoned, _session.FinalResult);
        }

        // ----------------------------------------------------------------
        // TC-08: RunSessionEndedEvent
        // ----------------------------------------------------------------

        [Test]
        public void FailRun_PublishesEndedEvent()
        {
            RunSessionEndedEvent received = default;
            EventBus.Subscribe<RunSessionEndedEvent>(e => received = e);

            _session.StartRun(RunConfig.CreateStandard());
            _runManager.BeginPlaying();
            _session.FailRun();

            Assert.AreEqual(RunResult.Failed, received.Result);
            Assert.AreEqual(0, received.FinalFloor);
        }

        // ----------------------------------------------------------------
        // TC-09: Tick updates time
        // ----------------------------------------------------------------

        [Test]
        public void Tick_WhenActive_UpdatesTime()
        {
            _session.StartRun(RunConfig.CreateStandard());
            _runManager.BeginPlaying();

            _mockTime = 5f;
            _session.Tick();

            Assert.AreEqual(5f, _runManager.Data.ElapsedTime, 0.1f);
        }

        // ----------------------------------------------------------------
        // TC-10: Tick during transition
        // ----------------------------------------------------------------

        [Test]
        public void Tick_DuringTransition_ProgressesTransition()
        {
            _session.StartRun(RunConfig.CreateStandard());
            _runManager.BeginPlaying();
            _session.CompleteFloor();

            Assert.IsTrue(_session.IsTransitioning);

            _mockTime = 1.1f;
            _session.Tick();

            _mockTime = 2.2f;
            _session.Tick();

            Assert.AreEqual(RunSessionState.Active, _session.State);
        }

        // ----------------------------------------------------------------
        // TC-11: RecordAnomalyFound
        // ----------------------------------------------------------------

        [Test]
        public void RecordAnomalyFound_WhenActive_Records()
        {
            _session.StartRun(RunConfig.CreateStandard());
            _runManager.BeginPlaying();

            _session.RecordAnomalyFound();

            Assert.AreEqual(1, _floorManager.CurrentFloorState.AnomaliesFound);
            Assert.AreEqual(1, _runManager.Data.AnomaliesDetected);
        }

        [Test]
        public void RecordAnomalyFound_NotActive_Ignored()
        {
            _session.RecordAnomalyFound();
            Assert.AreEqual(0, _runManager.Data.AnomaliesDetected);
        }

        // ----------------------------------------------------------------
        // TC-12: RecordPuzzleSolved
        // ----------------------------------------------------------------

        [Test]
        public void RecordPuzzleSolved_WhenActive_Records()
        {
            _session.StartRun(RunConfig.CreateStandard());
            _runManager.BeginPlaying();

            _session.RecordPuzzleSolved();

            Assert.AreEqual(1, _floorManager.CurrentFloorState.PuzzlesSolved);
            Assert.AreEqual(1, _runManager.Data.PuzzlesSolved);
        }

        // ----------------------------------------------------------------
        // TC-13: RecordPlayerDeath
        // ----------------------------------------------------------------

        [Test]
        public void RecordPlayerDeath_WhenActive_Records()
        {
            _session.StartRun(RunConfig.CreateStandard());
            _runManager.BeginPlaying();

            _session.RecordPlayerDeath();

            Assert.AreEqual(1, _runManager.Data.PlayerDeaths);
        }

        // ----------------------------------------------------------------
        // TC-14: AddScore
        // ----------------------------------------------------------------

        [Test]
        public void AddScore_WhenActive_Adds()
        {
            _session.StartRun(RunConfig.CreateStandard());
            _runManager.BeginPlaying();

            _session.AddScore(100, "test");

            Assert.AreEqual(100, _runManager.Data.Score);
        }

        // ----------------------------------------------------------------
        // TC-15: GetProgressSummary
        // ----------------------------------------------------------------

        [Test]
        public void GetProgressSummary_ReturnsString()
        {
            Assert.AreEqual("等待开始", _session.GetProgressSummary());

            _session.StartRun(RunConfig.CreateStandard());
            Assert.IsNotNull(_session.GetProgressSummary());
        }

        // ----------------------------------------------------------------
        // TC-16: Summary generation on end
        // ----------------------------------------------------------------

        [Test]
        public void FailRun_GeneratesSummary()
        {
            _session.StartRun(RunConfig.CreateStandard());
            _runManager.BeginPlaying();
            _session.FailRun();

            Assert.IsNotNull(_session.Summary);
        }

        // ----------------------------------------------------------------
        // TC-17: Cannot start while active
        // ----------------------------------------------------------------

        [Test]
        public void StartRun_WhileActive_ReturnsFalse()
        {
            _session.StartRun(RunConfig.CreateStandard());
            Assert.IsFalse(_session.StartRun(RunConfig.CreateStandard()));
        }

        // ----------------------------------------------------------------
        // TC-18: Reset
        // ----------------------------------------------------------------

        [Test]
        public void Reset_ClearsAllState()
        {
            _session.StartRun(RunConfig.CreateStandard());
            _session.FailRun();

            _session.Reset();

            Assert.AreEqual(RunSessionState.Idle, _session.State);
            Assert.IsNull(_session.Config);
            Assert.IsNull(_session.Summary);
        }

        // ----------------------------------------------------------------
        // TC-19: Restart after end
        // ----------------------------------------------------------------

        [Test]
        public void StartRun_AfterEnd_Works()
        {
            _session.StartRun(RunConfig.CreateStandard());
            _runManager.BeginPlaying();
            _session.FailRun();

            Assert.AreEqual(RunSessionState.Ended, _session.State);

            // Must reset before starting a new run
            _session.Reset();
            Assert.IsTrue(_session.StartRun(RunConfig.CreateEasy()));
            Assert.AreEqual(RunSessionState.Active, _session.State);
        }

        // ----------------------------------------------------------------
        // TC-20: GetFloorManager / GetRunManager
        // ----------------------------------------------------------------

        [Test]
        public void GetFloorManager_ReturnsInstance()
        {
            Assert.AreSame(_floorManager, _session.GetFloorManager());
        }

        [Test]
        public void GetRunManager_ReturnsInstance()
        {
            Assert.AreSame(_runManager, _session.GetRunManager());
        }
    }
}
