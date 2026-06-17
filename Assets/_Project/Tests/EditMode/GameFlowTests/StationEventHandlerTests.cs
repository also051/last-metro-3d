// ============================================================================
// StationEventHandlerTests.cs — Last Metro Tests
// ============================================================================
// Tests for StationEventHandler: room events, puzzle completion,
// rule violations, and entity kills.
// ============================================================================

using NUnit.Framework;
using LastMetro.Audio;
using LastMetro.Core;
using LastMetro.Events.Audio;
using LastMetro.Tests.EditMode.AudioTests;

namespace LastMetro.Tests.EditMode.GameFlowTests
{
    [TestFixture]
    public class StationEventHandlerTests
    {
        private MockAudioAdapter _audioAdapter;
        private RunManager _runManager;
        private SanitySystem _sanitySystem;
        private TerrorDirector _terrorDirector;
        private DifficultyManager _difficultyManager;
        private StationEventHandler _handler;

        [SetUp]
        public void SetUp()
        {
            _audioAdapter = new MockAudioAdapter();
            var ambient = new AmbientManager(_audioAdapter);
            _runManager = new RunManager();
            _sanitySystem = new SanitySystem(1);
            _terrorDirector = new TerrorDirector(_audioAdapter, ambient);
            _difficultyManager = new DifficultyManager();
            _handler = new StationEventHandler(_runManager, _sanitySystem, _terrorDirector, _difficultyManager);
            _runManager.StartRun();
            _runManager.BeginPlaying();
        }

        // ── Room events ──────────────────────────────────────────────

        [Test]
        public void OnRoomEntered_NormalRoom_NoTerrorChange()
        {
            _handler.OnRoomEntered(0, "Corridor", false);
            Assert.IsFalse(_handler.IsInAnomalyRoom);
            Assert.AreEqual(0f, _terrorDirector.GetContribution(TerrorSource.Darkness), 0.01f);
        }

        [Test]
        public void OnRoomEntered_AnomalyRoom_SetsTerror()
        {
            _handler.OnRoomEntered(1, "Platform", true);
            Assert.IsTrue(_handler.IsInAnomalyRoom);
            Assert.AreEqual(15f, _terrorDirector.GetContribution(TerrorSource.Darkness), 0.01f);
        }

        [Test]
        public void OnRoomLeft_ClearsAnomalyTerror()
        {
            _handler.OnRoomEntered(1, "Platform", true);
            _handler.OnRoomLeft(1);
            Assert.IsFalse(_handler.IsInAnomalyRoom);
            Assert.AreEqual(0f, _terrorDirector.GetContribution(TerrorSource.Darkness), 0.01f);
        }

        [Test]
        public void OnRoomLeft_NormalRoom_NoChange()
        {
            _handler.OnRoomEntered(0, "Corridor", false);
            _handler.OnRoomLeft(0);
            Assert.IsFalse(_handler.IsInAnomalyRoom);
        }

        // ── Puzzle events ────────────────────────────────────────────

        [Test]
        public void OnPuzzleCompleted_AwardsScore()
        {
            _handler.OnPuzzleCompleted(0, "CodeLock", 100, 30f);
            Assert.AreEqual(1, _runManager.Data.PuzzlesSolved);
            Assert.Greater(_runManager.Data.Score, 0);
        }

        [Test]
        public void OnPuzzleCompleted_ScalesByDifficulty()
        {
            _difficultyManager.SetFloor(5);
            _handler.OnPuzzleCompleted(0, "CodeLock", 100, 30f);
            // Floor 5 should have higher multiplier
            Assert.Greater(_runManager.Data.Score, 100);
        }

        // ── Rule events ──────────────────────────────────────────────

        [Test]
        public void OnRuleViolated_HighSeverity_SetsTerror()
        {
            _handler.OnRuleViolated("rule_1", "entity_spawn", 0.8f);
            Assert.Greater(_terrorDirector.GetContribution(TerrorSource.Event), 0f);
        }

        [Test]
        public void OnRuleViolated_LowSeverity_NoTerror()
        {
            _handler.OnRuleViolated("rule_1", "flicker", 0.3f);
            Assert.AreEqual(0f, _terrorDirector.GetContribution(TerrorSource.Event), 0.01f);
        }

        // ── Entity kill ──────────────────────────────────────────────

        [Test]
        public void OnEntityKillPlayer_IncrementsDeaths()
        {
            _handler.OnEntityKillPlayer(1, 1);
            Assert.AreEqual(1, _runManager.Data.PlayerDeaths);
        }

        [Test]
        public void OnEntityKillPlayer_MultipleTimes()
        {
            _handler.OnEntityKillPlayer(1, 1);
            _handler.OnEntityKillPlayer(2, 1);
            Assert.AreEqual(2, _runManager.Data.PlayerDeaths);
        }

        // ── Initial state ────────────────────────────────────────────

        [Test]
        public void IsInAnomalyRoom_FalseInitially()
        {
            Assert.IsFalse(_handler.IsInAnomalyRoom);
        }
    }
}
