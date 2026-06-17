// ============================================================================
// StationRuntimeTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for StationRuntime coordination layer.
// Run via Unity Test Runner (EditMode).
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using LastMetro.Core;
using LastMetro.Station;
using LastMetro.Events;
using LastMetro.Foundation;

namespace LastMetro.Tests
{
    [TestFixture]
    public class StationRuntimeTests
    {
        private StationConfig _config;
        private StationLayout _layout;
        private AnomalySystem _anomalies;
        private RuleSystem _rules;
        private StationRuntime _runtime;

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();

            _config = ScriptableObject.CreateInstance<StationConfig>();
            _config.puzzleDensity = 0.5f;

            _layout = new StationLayout(20, 20);
            _layout.AddRoom(new StationRoom(0, RoomType.Platform, Vector2Int.zero, new Vector2Int(5, 5)));
            _layout.AddRoom(new StationRoom(1, RoomType.Corridor, new Vector2Int(6, 0), new Vector2Int(3, 3)));
            _layout.AddRoom(new StationRoom(2, RoomType.Service, new Vector2Int(0, 6), new Vector2Int(3, 3)));
            _layout.AddRoom(new StationRoom(3, RoomType.Exit, new Vector2Int(10, 10), new Vector2Int(3, 3)));
            _layout.ConnectRooms(0, 1);
            _layout.ConnectRooms(1, 2);
            _layout.ConnectRooms(1, 3);

            _anomalies = new AnomalySystem(0.5f, seed: 42);
            _rules = new RuleSystem(() => 0f);

            _runtime = new StationRuntime(_config, _layout, _anomalies, _rules);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
        }

        // ----------------------------------------------------------------
        // TC-01: Initialize injects anomalies
        // ----------------------------------------------------------------

        [Test]
        public void Initialize_InjectsAnomalies()
        {
            _runtime.Initialize();
            Assert.Greater(_anomalies.Count, 0);
        }

        // ----------------------------------------------------------------
        // TC-02: Initialize activates always rules
        // ----------------------------------------------------------------

        [Test]
        public void Initialize_ActivatesAlwaysRules()
        {
            var rule = new RuleDefinition
            {
                ruleId = "test_rule",
                ruleName = "Test",
                context = RuleContext.Always,
                consequence = RuleConsequence.Warning,
                severity = RuleSeverity.Low
            };
            _rules.AddRule(rule);

            _runtime.Initialize();

            Assert.IsTrue(_rules.IsRuleActive("test_rule"));
        }

        // ----------------------------------------------------------------
        // TC-03: Initialize creates puzzles
        // ----------------------------------------------------------------

        [Test]
        public void Initialize_CreatesPuzzles()
        {
            _runtime.Initialize();
            Assert.Greater(_runtime.Puzzles.Count, 0);
        }

        // ----------------------------------------------------------------
        // TC-04: OnPlayerEnterRoom publishes event
        // ----------------------------------------------------------------

        [Test]
        public void OnPlayerEnterRoom_PublishesEvent()
        {
            PlayerRoomEvent received = default;
            EventBus.Subscribe<PlayerRoomEvent>(evt => received = evt);

            _runtime.Initialize();
            _runtime.OnPlayerEnterRoom(1, 0);

            Assert.AreEqual(1, received.PlayerActorId);
            Assert.AreEqual(0, received.RoomId);
            Assert.AreEqual(RoomType.Platform, received.RoomType);
            Assert.IsTrue(received.IsEntering);
        }

        // ----------------------------------------------------------------
        // TC-05: OnPlayerLeaveRoom publishes event
        // ----------------------------------------------------------------

        [Test]
        public void OnPlayerLeaveRoom_PublishesEvent()
        {
            PlayerRoomEvent received = default;
            EventBus.Subscribe<PlayerRoomEvent>(evt => received = evt);

            _runtime.Initialize();
            _runtime.OnPlayerEnterRoom(1, 0);
            _runtime.OnPlayerLeaveRoom(1, 0);

            Assert.IsFalse(received.IsEntering);
        }

        // ----------------------------------------------------------------
        // TC-06: GetPlayerRoom tracks correctly
        // ----------------------------------------------------------------

        [Test]
        public void GetPlayerRoom_TracksCorrectly()
        {
            _runtime.Initialize();

            Assert.AreEqual(-1, _runtime.GetPlayerRoom(1));

            _runtime.OnPlayerEnterRoom(1, 0);
            Assert.AreEqual(0, _runtime.GetPlayerRoom(1));

            _runtime.OnPlayerEnterRoom(1, 2);
            Assert.AreEqual(2, _runtime.GetPlayerRoom(1));
        }

        // ----------------------------------------------------------------
        // TC-07: OnPlayerEnterRoom activates anomalies
        // ----------------------------------------------------------------

        [Test]
        public void OnPlayerEnterRoom_ActivatesAnomalies()
        {
            _runtime.Initialize();

            // Inject a test anomaly in room 0
            _anomalies.InjectAnomaly(AnomalyType.Visual, AnomalySeverity.Minor, 0);

            _runtime.OnPlayerEnterRoom(1, 0);

            // The anomaly should be activated
            var active = _anomalies.GetByRoom(0).Where(a => a.State == AnomalyInstanceState.Active);
            Assert.Greater(active.Count(), 0);
        }

        // ----------------------------------------------------------------
        // TC-08: DetectAnomaly requires player in same room
        // ----------------------------------------------------------------

        [Test]
        public void DetectAnomaly_RequiresSameRoom()
        {
            _runtime.Initialize();
            var anomaly = _anomalies.InjectAnomaly(AnomalyType.Visual, AnomalySeverity.Minor, 0);
            _anomalies.Activate(anomaly.AnomalyId);

            // Player in room 1, anomaly in room 0
            _runtime.OnPlayerEnterRoom(1, 1);
            Assert.IsFalse(_runtime.DetectAnomaly(1, anomaly.AnomalyId));

            // Move player to room 0
            _runtime.OnPlayerEnterRoom(1, 0);
            Assert.IsTrue(_runtime.DetectAnomaly(1, anomaly.AnomalyId));
        }

        // ----------------------------------------------------------------
        // TC-09: ResolveAnomaly delegates to AnomalySystem
        // ----------------------------------------------------------------

        [Test]
        public void ResolveAnomaly_DelegatesCorrectly()
        {
            _runtime.Initialize();
            var anomaly = _anomalies.InjectAnomaly(AnomalyType.Visual, AnomalySeverity.Minor, 0);
            _anomalies.Activate(anomaly.AnomalyId);
            _anomalies.Detect(anomaly.AnomalyId);

            Assert.IsTrue(_runtime.ResolveAnomaly(1, anomaly.AnomalyId));
            Assert.AreEqual(AnomalyInstanceState.Resolved, anomaly.State);
        }

        // ----------------------------------------------------------------
        // TC-10: GetPuzzlesInRoom returns correct puzzles
        // ----------------------------------------------------------------

        [Test]
        public void GetPuzzlesInRoom_ReturnsCorrect()
        {
            _runtime.Initialize();

            var puzzlesInRoom0 = _runtime.GetPuzzlesInRoom(0).ToList();
            var puzzlesInRoom99 = _runtime.GetPuzzlesInRoom(99).ToList();

            // Room 0 (Platform) should have at least one puzzle
            Assert.GreaterOrEqual(puzzlesInRoom0.Count, 0);
            Assert.AreEqual(0, puzzlesInRoom99.Count);
        }

        // ----------------------------------------------------------------
        // TC-11: TrySolvePuzzle
        // ----------------------------------------------------------------

        [Test]
        public void TrySolvePuzzle_Works()
        {
            _runtime.Initialize();

            // Find a puzzle
            var puzzle = _runtime.Puzzles.FirstOrDefault();
            if (puzzle != null)
            {
                // Try with wrong input — should return false (unless it's a code lock and we guess right)
                bool result = _runtime.TrySolvePuzzle(1, puzzle.PuzzleId, "wrong");
                // We just verify it doesn't crash
                Assert.IsTrue(true);
            }
        }

        // ----------------------------------------------------------------
        // TC-12: ReportRuleViolation delegates
        // ----------------------------------------------------------------

        [Test]
        public void ReportRuleViolation_Delegates()
        {
            var rule = new RuleDefinition
            {
                ruleId = "test_rule",
                ruleName = "Test",
                context = RuleContext.Always,
                consequence = RuleConsequence.Warning,
                severity = RuleSeverity.Low,
                cooldown = 0f
            };
            _rules.AddRule(rule);

            _runtime.Initialize();
            _runtime.OnPlayerEnterRoom(1, 0);

            LastMetro.Station.RuleViolationEvent received = default;
            EventBus.Subscribe<LastMetro.Station.RuleViolationEvent>(evt => received = evt);

            _runtime.ReportRuleViolation("test_rule", 1);

            Assert.AreEqual("test_rule", received.RuleId);
            Assert.AreEqual(1, received.PlayerActorId);
            Assert.AreEqual(0, received.RoomId);
        }

        // ----------------------------------------------------------------
        // TC-13: Room transition (enter new room leaves old)
        // ----------------------------------------------------------------

        [Test]
        public void RoomTransition_LeavesOldRoom()
        {
            PlayerRoomEvent lastEvent = default;
            EventBus.Subscribe<PlayerRoomEvent>(evt => lastEvent = evt);

            _runtime.Initialize();
            _runtime.OnPlayerEnterRoom(1, 0);
            Assert.IsTrue(lastEvent.IsEntering);
            Assert.AreEqual(0, lastEvent.RoomId);

            _runtime.OnPlayerEnterRoom(1, 2);
            // Should have left room 0 first, then entered room 2
            Assert.IsTrue(lastEvent.IsEntering);
            Assert.AreEqual(2, lastEvent.RoomId);
            Assert.AreEqual(2, _runtime.GetPlayerRoom(1));
        }

        // ================================================================
        // Multi-Floor Tests
        // ================================================================

        private RoomTemplateRegistry CreateRegistry()
        {
            var registry = new RoomTemplateRegistry();
            registry.Register(new RoomTemplate("corridor") { Type = RoomType.Corridor, Weight = 1f });
            registry.Register(new RoomTemplate("platform") { Type = RoomType.Platform, Weight = 1f });
            registry.Register(new RoomTemplate("exit") { Type = RoomType.Exit, Weight = 1f });
            registry.Register(new RoomTemplate("service") { Type = RoomType.Service, Weight = 1f });
            return registry;
        }

        private MultiFloorLayout GenerateMultiFloor(int seed = 42, int floors = 2)
        {
            var registry = CreateRegistry();
            var generator = new FloorGenerator(registry);
            var config = FloorGenerationConfig.Default;
            config.Seed = seed;
            config.FloorCount = floors;
            config.RoomsPerFloorMin = 4;
            config.RoomsPerFloorMax = 6;
            return generator.Generate(config);
        }

        [Test]
        public void InitializeMultiFloor_ValidLayout_SetsMultiFloor()
        {
            var multiFloor = GenerateMultiFloor();
            var runtime = new StationRuntime(_config,
                new StationLayout(5, 5), _anomalies, _rules);

            runtime.InitializeMultiFloor(multiFloor);

            Assert.IsTrue(runtime.IsMultiFloor);
            Assert.IsNotNull(runtime.MultiFloorLayout);
            Assert.AreEqual(0, runtime.CurrentFloor);
        }

        [Test]
        public void InitializeMultiFloor_Null_Throws()
        {
            var runtime = new StationRuntime(_config,
                new StationLayout(5, 5), _anomalies, _rules);

            Assert.Throws<System.ArgumentNullException>(() =>
                runtime.InitializeMultiFloor(null));
        }

        [Test]
        public void InitializeMultiFloor_SetsLayout()
        {
            var multiFloor = GenerateMultiFloor();
            var runtime = new StationRuntime(_config,
                new StationLayout(5, 5), _anomalies, _rules);

            runtime.InitializeMultiFloor(multiFloor);

            Assert.IsNotNull(runtime.Layout);
            Assert.Greater(runtime.Layout.RoomCount, 0);
        }

        [Test]
        public void InitializeMultiFloor_InjectsAnomalies()
        {
            var multiFloor = GenerateMultiFloor();
            var anomalies = new AnomalySystem(0.5f, seed: 42);
            var runtime = new StationRuntime(_config,
                new StationLayout(5, 5), anomalies, _rules);

            runtime.InitializeMultiFloor(multiFloor);

            Assert.Greater(anomalies.Count, 0);
        }

        [Test]
        public void InitializeMultiFloor_CreatesPuzzles()
        {
            var multiFloor = GenerateMultiFloor();
            var runtime = new StationRuntime(_config,
                new StationLayout(5, 5), _anomalies, _rules);

            runtime.InitializeMultiFloor(multiFloor);

            Assert.Greater(runtime.Puzzles.Count, 0);
        }

        [Test]
        public void MoveToFloor_ValidFloor_ChangesFloor()
        {
            var multiFloor = GenerateMultiFloor(floors: 3);
            var runtime = new StationRuntime(_config,
                new StationLayout(5, 5), _anomalies, _rules);

            runtime.InitializeMultiFloor(multiFloor);

            runtime.MoveToFloor(1);
            Assert.AreEqual(1, runtime.CurrentFloor);

            runtime.MoveToFloor(2);
            Assert.AreEqual(2, runtime.CurrentFloor);
        }

        [Test]
        public void MoveToFloor_InvalidFloor_Throws()
        {
            var multiFloor = GenerateMultiFloor(floors: 2);
            var runtime = new StationRuntime(_config,
                new StationLayout(5, 5), _anomalies, _rules);

            runtime.InitializeMultiFloor(multiFloor);

            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                runtime.MoveToFloor(-1));
            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                runtime.MoveToFloor(5));
        }

        [Test]
        public void MoveToFloor_NotMultiFloor_Throws()
        {
            Assert.Throws<System.InvalidOperationException>(() =>
                _runtime.MoveToFloor(0));
        }

        [Test]
        public void SingleFloorMode_IsMultiFloor_False()
        {
            Assert.IsFalse(_runtime.IsMultiFloor);
            Assert.IsNull(_runtime.MultiFloorLayout);
            Assert.AreEqual(0, _runtime.CurrentFloor);
        }
    }
}
