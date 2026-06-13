// ============================================================================
// RunManagerTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for RunManager lifecycle and data tracking.
// Run via Unity Test Runner (EditMode).
// ============================================================================

using NUnit.Framework;
using LastMetro.Core;
using LastMetro.Events;
using LastMetro.Foundation;

namespace LastMetro.Tests
{
    [TestFixture]
    public class RunManagerTests
    {
        private RunManager _run;
        private float _mockTime;

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
            _mockTime = 0f;
            _run = new RunManager(() => _mockTime);
        }

        // ----------------------------------------------------------------
        // TC-01: Initial state is Lobby
        // ----------------------------------------------------------------

        [Test]
        public void InitialPhase_IsLobby()
        {
            Assert.AreEqual(RunPhase.Lobby, _run.Phase);
        }

        // ----------------------------------------------------------------
        // TC-02: StartRun transitions Lobby → Loading
        // ----------------------------------------------------------------

        [Test]
        public void StartRun_LobbyToLoading()
        {
            Assert.IsTrue(_run.StartRun());
            Assert.AreEqual(RunPhase.Loading, _run.Phase);
        }

        // ----------------------------------------------------------------
        // TC-03: StartRun resets data
        // ----------------------------------------------------------------

        [Test]
        public void StartRun_ResetsData()
        {
            _run.StartRun();
            _run.BeginPlaying();
            _run.AddScore(100, "test");
            _run.FailRun();
            _run.ShowSummary();
            _run.ReturnToLobby();

            _run.StartRun();
            Assert.AreEqual(0, _run.Data.Score);
            Assert.AreEqual(0, _run.Data.FloorIndex);
        }

        // ----------------------------------------------------------------
        // TC-04: Cannot start run from non-Lobby
        // ----------------------------------------------------------------

        [Test]
        public void StartRun_FromPlaying_Fails()
        {
            _run.StartRun();
            _run.BeginPlaying();

            Assert.IsFalse(_run.StartRun());
        }

        // ----------------------------------------------------------------
        // TC-05: BeginPlaying transitions Loading → Playing
        // ----------------------------------------------------------------

        [Test]
        public void BeginPlaying_LoadingToPlaying()
        {
            _run.StartRun();
            Assert.IsTrue(_run.BeginPlaying());
            Assert.AreEqual(RunPhase.Playing, _run.Phase);
            Assert.IsTrue(_run.IsActive);
        }

        // ----------------------------------------------------------------
        // TC-06: Cannot begin playing from non-Loading
        // ----------------------------------------------------------------

        [Test]
        public void BeginPlaying_FromLobby_Fails()
        {
            Assert.IsFalse(_run.BeginPlaying());
        }

        // ----------------------------------------------------------------
        // TC-07: CompleteFloor transitions Playing → Completed
        // ----------------------------------------------------------------

        [Test]
        public void CompleteFloor_PlayingToCompleted()
        {
            _run.StartRun();
            _run.BeginPlaying();

            Assert.IsTrue(_run.CompleteFloor());
            Assert.AreEqual(RunPhase.Completed, _run.Phase);
        }

        // ----------------------------------------------------------------
        // TC-08: AdvanceFloor transitions Completed → Loading
        // ----------------------------------------------------------------

        [Test]
        public void AdvanceFloor_CompletedToLoading()
        {
            _run.StartRun();
            _run.BeginPlaying();
            _run.CompleteFloor();

            Assert.IsTrue(_run.AdvanceFloor());
            Assert.AreEqual(RunPhase.Loading, _run.Phase);
            Assert.AreEqual(1, _run.Data.FloorIndex);
        }

        // ----------------------------------------------------------------
        // TC-09: AdvanceFloor publishes FloorChangedEvent
        // ----------------------------------------------------------------

        [Test]
        public void AdvanceFloor_PublishesEvent()
        {
            FloorChangedEvent received = default;
            EventBus.Subscribe<FloorChangedEvent>(evt => received = evt);

            _run.StartRun();
            _run.BeginPlaying();
            _run.CompleteFloor();
            _run.AdvanceFloor();

            Assert.AreEqual(0, received.OldFloor);
            Assert.AreEqual(1, received.NewFloor);
        }

        // ----------------------------------------------------------------
        // TC-10: FailRun transitions Playing → Failed
        // ----------------------------------------------------------------

        [Test]
        public void FailRun_PlayingToFailed()
        {
            _run.StartRun();
            _run.BeginPlaying();

            Assert.IsTrue(_run.FailRun());
            Assert.AreEqual(RunPhase.Failed, _run.Phase);
        }

        // ----------------------------------------------------------------
        // TC-11: ShowSummary from Completed
        // ----------------------------------------------------------------

        [Test]
        public void ShowSummary_FromCompleted()
        {
            _run.StartRun();
            _run.BeginPlaying();
            _run.CompleteFloor();

            Assert.IsTrue(_run.ShowSummary());
            Assert.AreEqual(RunPhase.Summary, _run.Phase);
        }

        [Test]
        public void ShowSummary_FromFailed()
        {
            _run.StartRun();
            _run.BeginPlaying();
            _run.FailRun();

            Assert.IsTrue(_run.ShowSummary());
            Assert.AreEqual(RunPhase.Summary, _run.Phase);
        }

        // ----------------------------------------------------------------
        // TC-12: ReturnToLobby
        // ----------------------------------------------------------------

        [Test]
        public void ReturnToLobby_SummaryToLobby()
        {
            _run.StartRun();
            _run.BeginPlaying();
            _run.FailRun();
            _run.ShowSummary();

            Assert.IsTrue(_run.ReturnToLobby());
            Assert.AreEqual(RunPhase.Lobby, _run.Phase);
        }

        // ----------------------------------------------------------------
        // TC-13: RunPhaseChangedEvent published on transitions
        // ----------------------------------------------------------------

        [Test]
        public void Transition_PublishesRunPhaseChangedEvent()
        {
            RunPhaseChangedEvent received = default;
            EventBus.Subscribe<RunPhaseChangedEvent>(evt => received = evt);

            _run.StartRun();

            Assert.AreEqual(RunPhase.Lobby, received.OldPhase);
            Assert.AreEqual(RunPhase.Loading, received.NewPhase);
        }

        // ----------------------------------------------------------------
        // TC-14: AddScore during Playing
        // ----------------------------------------------------------------

        [Test]
        public void AddScore_DuringPlaying_IncreasesScore()
        {
            _run.StartRun();
            _run.BeginPlaying();

            _run.AddScore(100, "test");
            Assert.AreEqual(100, _run.Data.Score);
        }

        [Test]
        public void AddScore_OutsidePlaying_Ignored()
        {
            _run.StartRun(); // Loading phase

            _run.AddScore(100, "test");
            Assert.AreEqual(0, _run.Data.Score);
        }

        // ----------------------------------------------------------------
        // TC-15: AddScore publishes event
        // ----------------------------------------------------------------

        [Test]
        public void AddScore_PublishesEvent()
        {
            RunScoreChangedEvent received = default;
            EventBus.Subscribe<RunScoreChangedEvent>(evt => received = evt);

            _run.StartRun();
            _run.BeginPlaying();
            _run.AddScore(50, "reason");

            Assert.AreEqual(0, received.OldScore);
            Assert.AreEqual(50, received.NewScore);
            Assert.AreEqual("reason", received.Reason);
        }

        // ----------------------------------------------------------------
        // TC-16: Record methods only work during Playing
        // ----------------------------------------------------------------

        [Test]
        public void RecordMethods_OutsidePlaying_Ignored()
        {
            _run.StartRun(); // Loading

            _run.RecordAnomalyDetected();
            _run.RecordAnomalyResolved();
            _run.RecordPuzzleSolved();
            _run.RecordPlayerDeath();
            _run.RecordEntityAvoided();
            _run.RecordSanityEvent();

            Assert.AreEqual(0, _run.Data.AnomaliesDetected);
            Assert.AreEqual(0, _run.Data.AnomaliesResolved);
            Assert.AreEqual(0, _run.Data.PuzzlesSolved);
            Assert.AreEqual(0, _run.Data.PlayerDeaths);
            Assert.AreEqual(0, _run.Data.EntitiesAvoided);
            Assert.AreEqual(0, _run.Data.SanityEventsTriggered);
        }

        // ----------------------------------------------------------------
        // TC-17: Record methods during Playing
        // ----------------------------------------------------------------

        [Test]
        public void RecordMethods_DuringPlaying_TrackCorrectly()
        {
            _run.StartRun();
            _run.BeginPlaying();

            _run.RecordAnomalyDetected();
            _run.RecordAnomalyDetected();
            _run.RecordAnomalyResolved();
            _run.RecordPuzzleSolved();
            _run.RecordPlayerDeath();
            _run.RecordEntityAvoided();
            _run.RecordSanityEvent();

            Assert.AreEqual(2, _run.Data.AnomaliesDetected);
            Assert.AreEqual(1, _run.Data.AnomaliesResolved);
            Assert.AreEqual(1, _run.Data.PuzzlesSolved);
            Assert.AreEqual(1, _run.Data.PlayerDeaths);
            Assert.AreEqual(1, _run.Data.EntitiesAvoided);
            Assert.AreEqual(1, _run.Data.SanityEventsTriggered);
        }

        // ----------------------------------------------------------------
        // TC-18: UpdateTime tracks elapsed
        // ----------------------------------------------------------------

        [Test]
        public void UpdateTime_TracksElapsed()
        {
            _run.StartRun();
            _run.BeginPlaying();
            _mockTime = 5f;
            _run.UpdateTime();

            Assert.AreEqual(5f, _run.Data.ElapsedTime, 0.1f);
        }

        // ----------------------------------------------------------------
        // TC-19: RunPhase enum values
        // ----------------------------------------------------------------

        [Test]
        public void RunPhase_HasExpectedValues()
        {
            Assert.AreEqual(6, System.Enum.GetValues(typeof(RunPhase)).Length);
        }

        // ----------------------------------------------------------------
        // TC-20: Full lifecycle test
        // ----------------------------------------------------------------

        [Test]
        public void FullLifecycle_LobbyToSummaryAndBack()
        {
            Assert.AreEqual(RunPhase.Lobby, _run.Phase);

            _run.StartRun();
            Assert.AreEqual(RunPhase.Loading, _run.Phase);

            _run.BeginPlaying();
            Assert.AreEqual(RunPhase.Playing, _run.Phase);

            _run.RecordAnomalyDetected();
            _run.AddScore(100, "test");
            _mockTime = 10f;
            _run.UpdateTime();

            _run.CompleteFloor();
            Assert.AreEqual(RunPhase.Completed, _run.Phase);

            _run.AdvanceFloor();
            Assert.AreEqual(RunPhase.Loading, _run.Phase);
            Assert.AreEqual(1, _run.Data.FloorIndex);

            _run.BeginPlaying();
            _run.FailRun();
            Assert.AreEqual(RunPhase.Failed, _run.Phase);

            _run.ShowSummary();
            Assert.AreEqual(RunPhase.Summary, _run.Phase);

            _run.ReturnToLobby();
            Assert.AreEqual(RunPhase.Lobby, _run.Phase);
        }
    }
}
