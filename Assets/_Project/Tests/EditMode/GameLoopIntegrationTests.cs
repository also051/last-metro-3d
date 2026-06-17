// ============================================================================
// GameLoopIntegrationTests.cs — Last Metro Tests
// ============================================================================
// 端到端集成测试 — 验证完整游戏循环。
// 从大厅 → 加载 → 游戏 → 完成/失败 → 结算。
// 验证所有系统协同工作。
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using LastMetro.Audio;
using LastMetro.Core;
using LastMetro.Events;
using LastMetro.Events.Audio;
using LastMetro.Events.Entity;
using LastMetro.Foundation;
using LastMetro.Network;
using LastMetro.Player;
using LastMetro.Station;

namespace LastMetro.Tests
{
    // ====================================================================
    // Mock adapters for integration tests
    // ====================================================================

    public class MockIntegrationAudioAdapter : IAudioAdapter
    {
        public bool IsBGMPlaying { get; set; }
        public string CurrentBGMTrack { get; set; }
        public AudioVolumeSettings CurrentVolumeSettings { get; set; } = AudioVolumeSettings.Default;

        private int _nextHandle = 1;
        private readonly Dictionary<int, bool> _loops = new();

        public int PlaySFX(string clipId, AudioCategory category, float volumeScale = 1f) => _nextHandle++;
        public void StopSFX(int handle) { }
        public int StartLoop(string clipId, AudioCategory category, float volume = 1f) { int h = _nextHandle++; _loops[h] = true; return h; }
        public void StopLoop(int handle, float fadeDuration = 0f) { _loops.Remove(handle); }
        public void SetLoopVolume(int handle, float targetVolume, float fadeDuration = 0f) { }
        public void PlayBGM(string trackId, float fadeDuration = 1f) { CurrentBGMTrack = trackId; IsBGMPlaying = true; }
        public void StopBGM(float fadeDuration = 1f) { IsBGMPlaying = false; CurrentBGMTrack = null; }
        public void ApplyVolumeSettings(AudioVolumeSettings settings) { CurrentVolumeSettings = settings; }
        public void SetMasterVolume(float volume, float fadeDuration = 0f) { }
        public void SetCategoryVolume(AudioCategory category, float volume, float fadeDuration = 0f) { }
        public bool IsLoopPlaying(int handle) => _loops.ContainsKey(handle);
        public void StopAll(float fadeDuration = 0f) { _loops.Clear(); IsBGMPlaying = false; }
    }

    public class MockIntegrationNetworkAdapter : IGameNetworkAdapter
    {
        public ConnectionState State { get; set; } = ConnectionState.InRoom;
        public int LocalActorId { get; set; } = 1;
        public bool IsHost { get; set; } = true;
        public bool IsConnected => State != ConnectionState.Disconnected;

        public int CreateRoomCalls;
        public string CreateRoom(NetworkRoomSettings settings) { CreateRoomCalls++; return "room_1"; }
        public bool JoinRoom(string roomId) => true;
        public bool JoinRandomRoom(NetworkRoomSettings filter = null) => true;
        public void LeaveRoom() { State = ConnectionState.InLobby; }
        public NetworkRoom GetCurrentRoom() => null;
        public IReadOnlyList<NetworkRoomInfo> GetRoomList() => new List<NetworkRoomInfo>();
        public void SetReady(bool ready) { }
        public bool KickPlayer(int actorId) => true;
        public IReadOnlyList<NetworkPlayerData> GetPlayers() => new List<NetworkPlayerData>();
        public NetworkPlayerData GetPlayer(int actorId) => null;
        public void UpdateLocalPlayer(NetworkPlayerData data) { }
        public void SendToAll(string eventType, byte[] data, DeliveryMode mode) { }
        public void SendToPlayer(int actorId, string eventType, byte[] data, DeliveryMode mode) { }
        public void SendToHost(string eventType, byte[] data, DeliveryMode mode) { }
        public void OnMessage(string eventType, System.Action<int, byte[]> handler) { }
        public void OffMessage(string eventType, System.Action<int, byte[]> handler) { }
    }

    // ====================================================================
    // Game loop integration tests
    // ====================================================================

    [TestFixture]
    public class GameLoopIntegrationTests
    {
        private RunManager _runManager;
        private DifficultyManager _difficultyManager;
        private SanitySystem _sanitySystem;
        private TerrorDirector _terrorDirector;
        private MockIntegrationAudioAdapter _audioAdapter;
        private GameFlowManager _gameFlow;

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
            _audioAdapter = new MockIntegrationAudioAdapter();
            _runManager = new RunManager(() => 0f);
            _difficultyManager = new DifficultyManager();
            _sanitySystem = new SanitySystem(1, () => 0f);
            var ambientManager = new AmbientManager(_audioAdapter);
            _terrorDirector = new TerrorDirector(_audioAdapter, ambientManager, () => 0f);

            var ctx = new GameFlowContext
            {
                RunManager = _runManager,
                DifficultyManager = _difficultyManager,
                SanitySystem = _sanitySystem,
                TerrorDirector = _terrorDirector,
                AmbientManager = ambientManager
            };
            _gameFlow = new GameFlowManager(ctx);
            _gameFlow.Initialize();
        }

        // ── Full game loop ────────────────────────────────────────────

        [Test]
        public void FullLoop_Loading_Playing_Completed_Summary()
        {
            Assert.AreEqual(RunPhase.Lobby, _runManager.Phase);

            _runManager.StartRun();
            Assert.AreEqual(RunPhase.Loading, _runManager.Phase);

            _runManager.BeginPlaying();
            Assert.AreEqual(RunPhase.Playing, _runManager.Phase);

            _runManager.CompleteFloor();
            Assert.AreEqual(RunPhase.Completed, _runManager.Phase);

            _runManager.ShowSummary();
            Assert.AreEqual(RunPhase.Summary, _runManager.Phase);

            _runManager.ReturnToLobby();
            Assert.AreEqual(RunPhase.Lobby, _runManager.Phase);
        }

        [Test]
        public void FullLoop_Loading_Playing_Failed_Summary()
        {
            _runManager.StartRun();
            _runManager.BeginPlaying();

            _runManager.FailRun();
            Assert.AreEqual(RunPhase.Failed, _runManager.Phase);

            _runManager.ShowSummary();
            Assert.AreEqual(RunPhase.Summary, _runManager.Phase);
        }

        [Test]
        public void FullLoop_MultipleFloors()
        {
            _runManager.StartRun();
            _runManager.BeginPlaying();

            // Floor 0
            _runManager.RecordAnomalyDetected();
            _runManager.RecordAnomalyResolved();
            _runManager.CompleteFloor();
            _runManager.AdvanceFloor();

            // Floor 1
            Assert.AreEqual(RunPhase.Loading, _runManager.Phase);
            _runManager.BeginPlaying();
            Assert.AreEqual(1, _runManager.Data.FloorIndex);

            _runManager.RecordPuzzleSolved();
            _runManager.CompleteFloor();
            _runManager.ShowSummary();

            Assert.AreEqual(1, _runManager.Data.AnomaliesResolved);
            Assert.AreEqual(1, _runManager.Data.PuzzlesSolved);
        }

        // ── Phase transitions publish events ──────────────────────────

        [Test]
        public void PhaseTransitions_PublishEvents()
        {
            var phases = new List<RunPhase>();
            EventBus.Subscribe<RunPhaseChangedEvent>(evt => phases.Add(evt.NewPhase));

            _runManager.StartRun();
            _runManager.BeginPlaying();
            _runManager.CompleteFloor();

            Assert.AreEqual(3, phases.Count);
            Assert.AreEqual(RunPhase.Loading, phases[0]);
            Assert.AreEqual(RunPhase.Playing, phases[1]);
            Assert.AreEqual(RunPhase.Completed, phases[2]);
        }

        // ── Score tracking ────────────────────────────────────────────

        [Test]
        public void ScoreTracking_AccumulatesCorrectly()
        {
            _runManager.StartRun();
            _runManager.BeginPlaying();

            _runManager.AddScore(100, "anomaly");
            _runManager.AddScore(200, "puzzle");

            Assert.AreEqual(300, _runManager.Data.Score);
        }

        [Test]
        public void ScoreTracking_IgnoresOutsidePlaying()
        {
            _runManager.AddScore(100, "anomaly"); // Lobby phase
            Assert.AreEqual(0, _runManager.Data.Score);
        }

        // ── GameFlow event routing ────────────────────────────────────

        [Test]
        public void GameFlow_EntityNearPlayer_IncreasesTerror()
        {
            _runManager.StartRun();
            _runManager.BeginPlaying();

            EventBus.Publish(new EntityNearPlayerEvent(1, EntityType.Watcher, 3f, false));

            // TerrorDirector should have entity contribution
            Assert.Greater(_terrorDirector.TerrorLevel, 0f);
        }

        [Test]
        public void GameFlow_AnomalyActivated_IncreasesTerror()
        {
            _runManager.StartRun();
            _runManager.BeginPlaying();

            EventBus.Publish(new AnomalyInstanceStateChangedEvent(
                0, AnomalyType.Visual, AnomalySeverity.Moderate,
                AnomalyInstanceState.Dormant, AnomalyInstanceState.Active, 0));

            Assert.Greater(_terrorDirector.TerrorLevel, 0f);
        }

        [Test]
        public void GameFlow_AnomalyResolved_ClearsTerror()
        {
            _runManager.StartRun();
            _runManager.BeginPlaying();

            // Activate
            EventBus.Publish(new AnomalyInstanceStateChangedEvent(
                0, AnomalyType.Visual, AnomalySeverity.Moderate,
                AnomalyInstanceState.Dormant, AnomalyInstanceState.Active, 0));
            float activeTerror = _terrorDirector.TerrorLevel;

            // Resolve
            EventBus.Publish(new AnomalyInstanceStateChangedEvent(
                0, AnomalyType.Visual, AnomalySeverity.Moderate,
                AnomalyInstanceState.Active, AnomalyInstanceState.Resolved, 0));

            Assert.Less(_terrorDirector.TerrorLevel, activeTerror);
        }

        // ── Difficulty scaling ─────────────────────────────────────────

        [Test]
        public void Difficulty_ScalesWithFloor()
        {
            _difficultyManager.SetFloor(0);
            float easySpeed = _difficultyManager.GetEntitySpeedMultiplier();

            _difficultyManager.SetFloor(9);
            float nightmareSpeed = _difficultyManager.GetEntitySpeedMultiplier();

            Assert.Greater(nightmareSpeed, easySpeed);
        }

        [Test]
        public void Difficulty_TierChangesCorrectly()
        {
            _difficultyManager.SetFloor(0);
            Assert.AreEqual(DifficultyTier.Easy, _difficultyManager.CurrentTier);

            _difficultyManager.SetFloor(3);
            Assert.AreEqual(DifficultyTier.Normal, _difficultyManager.CurrentTier);

            _difficultyManager.SetFloor(6);
            Assert.AreEqual(DifficultyTier.Hard, _difficultyManager.CurrentTier);

            _difficultyManager.SetFloor(9);
            Assert.AreEqual(DifficultyTier.Nightmare, _difficultyManager.CurrentTier);
        }
    }

    // ====================================================================
    // Content generation integration tests
    // ====================================================================

    [TestFixture]
    public class ContentGenerationIntegrationTests
    {
        private RuleBook _ruleBook;
        private StationContentGenerator _generator;

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
            _ruleBook = new RuleBook(seed: 42);
            _generator = StationContentGenerator.CreateDefault(_ruleBook, seed: 42);

            // Register templates
            for (int i = 0; i < 30; i++)
            {
                _ruleBook.AddTemplate(new RuleTemplate
                {
                    templateId = $"template_{i}",
                    ruleName = $"Rule {i}",
                    description = $"Test rule {i}",
                    stationTypes = new List<StationType>
                    {
                        StationType.Transfer, StationType.Terminal,
                        StationType.Abandoned, StationType.Underground
                    },
                    roomTypes = new List<RoomType> { RoomType.Platform, RoomType.Corridor },
                    context = i % 3 == 0 ? RuleContext.Always : RuleContext.InRoom,
                    consequence = (RuleConsequence)(i % 5),
                    severity = (RuleSeverity)(i % 3),
                    minFloor = 0,
                    maxFloor = 99,
                    weight = 1f + (i % 3) * 0.5f,
                    cooldown = 2f,
                    isGlobal = i % 3 == 0
                });
            }
        }

        [Test]
        public void Generate_Transfer_ContainsContent()
        {
            var layout = CreateLayout(5);
            var content = _generator.Generate(StationType.Transfer, 1, layout);

            Assert.IsNotNull(content);
            Assert.Greater(content.Rules.Count, 0);
            Assert.Greater(content.Puzzles.Count, 0);
            Assert.Greater(content.AnomalyIntensity, 0f);
        }

        [Test]
        public void Generate_Underground_HasMoreContent()
        {
            var layout = CreateLayout(10);

            var transfer = _generator.Generate(StationType.Transfer, 1, layout);
            var underground = _generator.Generate(StationType.Underground, 1, layout);

            Assert.GreaterOrEqual(underground.Rules.Count, transfer.Rules.Count);
            Assert.GreaterOrEqual(underground.AnomalyIntensity, transfer.AnomalyIntensity);
        }

        [Test]
        public void Generate_HigherFloor_MoreContent()
        {
            var layout = CreateLayout(10);

            var floor1 = _generator.Generate(StationType.Transfer, 1, layout);
            var floor5 = _generator.Generate(StationType.Transfer, 5, layout);

            Assert.GreaterOrEqual(floor5.Rules.Count, floor1.Rules.Count);
            Assert.Greater(floor5.AnomalyIntensity, floor1.AnomalyIntensity);
            Assert.Greater(floor5.TerrorLevel, floor1.TerrorLevel);
        }

        [Test]
        public void Generate_PuzzlesHaveValidTypes()
        {
            var layout = CreateLayout(10);
            var content = _generator.Generate(StationType.Transfer, 2, layout);

            foreach (var puzzle in content.Puzzles)
            {
                Assert.IsNotNull(puzzle);
                Assert.GreaterOrEqual(puzzle.RoomId, 0);
                Assert.AreEqual(PuzzleState.Inactive, puzzle.State);
            }
        }

        [Test]
        public void Generate_AnomaliesHaveValidData()
        {
            var layout = CreateLayout(15);
            var content = _generator.Generate(StationType.Abandoned, 5, layout);

            foreach (var anomaly in content.Anomalies)
            {
                Assert.IsNotNull(anomaly);
                Assert.GreaterOrEqual(anomaly.AnomalyId, 0);
                Assert.AreEqual(AnomalyInstanceState.Dormant, anomaly.State);
            }
        }

        [Test]
        public void Generate_AllStationTypes_Work()
        {
            var layout = CreateLayout(5);

            var transfer = _generator.Generate(StationType.Transfer, 1, layout);
            var terminal = _generator.Generate(StationType.Terminal, 1, layout);
            var abandoned = _generator.Generate(StationType.Abandoned, 1, layout);
            var underground = _generator.Generate(StationType.Underground, 1, layout);

            Assert.IsNotNull(transfer);
            Assert.IsNotNull(terminal);
            Assert.IsNotNull(abandoned);
            Assert.IsNotNull(underground);
        }

        private StationLayout CreateLayout(int roomCount)
        {
            var layout = new StationLayout(20, 20);
            for (int i = 0; i < roomCount; i++)
            {
                var room = new StationRoom(i, RoomType.Platform,
                    new Vector2Int(i * 5, 0), new Vector2Int(4, 4));
                layout.AddRoom(room);
            }
            return layout;
        }
    }

    // ====================================================================
    // Cross-system integration tests
    // ====================================================================

    [TestFixture]
    public class CrossSystemIntegrationTests
    {
        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
        }

        // ── Puzzle + Anomaly integration ──────────────────────────────

        [Test]
        public void PuzzleSolved_CanTriggerAnomalyResolution()
        {
            var anomalySystem = new AnomalySystem(0.5f, seed: 42);
            var anomaly = anomalySystem.InjectAnomaly(AnomalyType.Visual, AnomalySeverity.Moderate, 0);
            anomalySystem.Activate(anomaly.AnomalyId);
            anomalySystem.Detect(anomaly.AnomalyId);

            var puzzle = new CodeLockPuzzle(0, 0, "1234");
            puzzle.Activate();

            // Solve puzzle
            bool solved = puzzle.TrySolve(1, "1234");
            Assert.IsTrue(solved);

            // Resolve anomaly
            bool resolved = anomalySystem.Resolve(anomaly.AnomalyId, 1);
            Assert.IsTrue(resolved);
            Assert.AreEqual(AnomalyInstanceState.Resolved, anomaly.State);
        }

        // ── Rule + Violation integration ──────────────────────────────

        [Test]
        public void RuleViolation_EscalatesOverTime()
        {
            float mockTime = 0f;
            var ruleSystem = new RuleSystem(() => mockTime);
            var tracker = new RuleViolationTracker();

            var rule = new RuleDefinition
            {
                ruleId = "no_running",
                ruleName = "禁止奔跑",
                context = RuleContext.Always,
                consequence = RuleConsequence.SanityDrain,
                severity = RuleSeverity.Medium,
                cooldown = 1f
            };
            ruleSystem.AddRule(rule);

            // Multiple violations
            for (int i = 0; i < 6; i++)
            {
                mockTime = i * 2f; // Past cooldown
                bool reported = ruleSystem.ReportViolation("no_running", 1, 0);
                if (reported)
                {
                    tracker.RecordViolation(1, "no_running",
                        RuleConsequence.SanityDrain, RuleSeverity.Medium, mockTime, 0);
                }
            }

            Assert.AreEqual(6, tracker.GetViolationCount(1));
            Assert.Greater(tracker.GetEscalationMultiplier(1), 1f);
            Assert.IsTrue(tracker.IsRepeatOffender(1, "no_running", threshold: 3));
        }

        // ── VoiceChat + PlayerSync integration ────────────────────────

        [Test]
        public void VoiceChat_ProximityBasedOnPlayerPositions()
        {
            var adapter = new MockVoiceAdapter();
            var voiceChat = new VoiceChatManager(adapter);

            voiceChat.Initialize(1, "Host");
            voiceChat.AddPlayer(2, "Guest");

            // Players close together
            voiceChat.UpdateLocalPosition(Vector3.zero);
            voiceChat.UpdatePlayerPosition(2, new Vector3(5, 0, 0));
            voiceChat.Tick();

            float nearVolume = voiceChat.GetPlayer(2).Volume;

            // Players far apart
            voiceChat.UpdatePlayerPosition(2, new Vector3(25, 0, 0));
            voiceChat.Tick();

            float farVolume = voiceChat.GetPlayer(2).Volume;

            Assert.Greater(nearVolume, farVolume);
        }

        // ── Save + RunManager integration ─────────────────────────────

        [Test]
        public void SaveExport_CapturesRunState()
        {
            var runManager = new RunManager(() => 0f);
            var sanitySystem = new SanitySystem(1, () => 0f);
            var exporter = new RunResultExporter(runManager, sanitySystem);

            runManager.StartRun();
            runManager.BeginPlaying();
            runManager.RecordAnomalyDetected();
            runManager.RecordAnomalyResolved(0); // No score from anomaly
            runManager.RecordPuzzleSolved(0);     // No score from puzzle

            var saveData = exporter.ExportToSaveData();

            Assert.AreEqual(0, saveData.CurrentRun.Score);
            Assert.AreEqual(1, saveData.CurrentRun.AnomaliesDetected);
            Assert.AreEqual(1, saveData.CurrentRun.PuzzlesSolved);
            Assert.IsTrue(saveData.CurrentRun.HasActiveRun);
        }

        [Test]
        public void Summary_GeneratesCorrectGrade()
        {
            var runManager = new RunManager(() => 0f);
            var sanitySystem = new SanitySystem(1, () => 0f);
            var exporter = new RunResultExporter(runManager, sanitySystem);

            runManager.StartRun();
            runManager.BeginPlaying();
            runManager.AddScore(6000, "test");
            // Set floor to 5+ for S grade
            runManager.CompleteFloor();
            runManager.AdvanceFloor(); // floor 1
            runManager.BeginPlaying();
            runManager.CompleteFloor();
            runManager.AdvanceFloor(); // floor 2
            runManager.BeginPlaying();
            runManager.CompleteFloor();
            runManager.AdvanceFloor(); // floor 3
            runManager.BeginPlaying();
            runManager.CompleteFloor();
            runManager.AdvanceFloor(); // floor 4
            runManager.BeginPlaying();
            runManager.CompleteFloor();
            runManager.AdvanceFloor(); // floor 5

            var summary = exporter.GenerateSummary();

            Assert.AreEqual("S", summary.Grade);
            Assert.AreEqual(6000, summary.Score);
        }

        // ── Network + Lobby integration ───────────────────────────────

        [Test]
        public void NetworkLobby_RoomLifecycle()
        {
            var adapter = new MockIntegrationNetworkAdapter();
            Assert.AreEqual(ConnectionState.InRoom, adapter.State);

            adapter.LeaveRoom();
            Assert.AreEqual(ConnectionState.InLobby, adapter.State);
        }

        // ── EventBus integration ──────────────────────────────────────

        [Test]
        public void EventBus_CrossSystem_EventsFlow()
        {
            var receivedEvents = new List<string>();

            EventBus.Subscribe<RunPhaseChangedEvent>(evt =>
                receivedEvents.Add($"Phase:{evt.NewPhase}"));
            EventBus.Subscribe<DifficultyChangedEvent>(evt =>
                receivedEvents.Add($"Difficulty:{evt.NewTier}"));

            var runManager = new RunManager(() => 0f);
            var difficultyManager = new DifficultyManager();

            runManager.StartRun(); // → Loading
            runManager.BeginPlaying(); // → Playing
            difficultyManager.SetFloor(3); // → Normal tier

            Assert.IsTrue(receivedEvents.Contains("Phase:Loading"));
            Assert.IsTrue(receivedEvents.Contains("Phase:Playing"));
            Assert.IsTrue(receivedEvents.Contains("Difficulty:Normal"));
        }
    }
}
