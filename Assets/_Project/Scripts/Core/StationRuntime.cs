// ============================================================================
// StationRuntime.cs — Last Metro Core
// ============================================================================
// Assembles all station systems into a running instance.
// Wires StationGenerator → AnomalySystem → RuleSystem → PuzzleBase together.
// Manages room enter/leave triggers and cross-system coordination.
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using LastMetro.Events;
using LastMetro.Events.Entity;
using LastMetro.Audio;
using LastMetro.Foundation;
using LastMetro.Interaction;
using LastMetro.Station;
using LastMetro.Visual;
using UnityEngine;

namespace LastMetro.Core
{
    /// <summary>
    /// Event published when a player enters/leaves a room.
    /// </summary>
    public readonly struct PlayerRoomEvent
    {
        public readonly int PlayerActorId;
        public readonly int RoomId;
        public readonly RoomType RoomType;
        public readonly bool IsEntering;

        public PlayerRoomEvent(int playerActorId, int roomId, RoomType roomType, bool isEntering)
        {
            PlayerActorId = playerActorId;
            RoomId = roomId;
            RoomType = roomType;
            IsEntering = isEntering;
        }
    }

    /// <summary>
    /// Runtime state for a generated station. Coordinates all subsystems.
    /// </summary>
    public class StationRuntime
    {
        /// <summary>The generated layout (single-floor or merged multi-floor).</summary>
        public StationLayout Layout { get; private set; }

        /// <summary>The config used for generation.</summary>
        public StationConfig Config { get; }

        /// <summary>Anomaly system instance.</summary>
        public AnomalySystem Anomalies { get; }

        /// <summary>Rule system instance.</summary>
        public RuleSystem Rules { get; }

        /// <summary>Puzzles in this station.</summary>
        public IReadOnlyList<PuzzleBase> Puzzles => _puzzles;

        /// <summary>Interaction manager for this station.</summary>
        public InteractionManager Interactions { get; private set; }

        /// <summary>Audio manager for this station.</summary>
        public AudioManager Audio { get; private set; }

        /// <summary>Post-processing manager for visual effects.</summary>
        public PostProcessManager PostProcess { get; private set; }

        /// <summary>Terror-driven visual effects.</summary>
        public TerrorVisualEffects TerrorVisual { get; private set; }

        /// <summary>Transient screen effects (flash, fade, shake).</summary>
        public ScreenEffects ScreenFx { get; private set; }

        /// <summary>Multi-floor layout (null if single-floor mode).</summary>
        public MultiFloorLayout MultiFloorLayout { get; private set; }

        /// <summary>Current floor index (0-based, always 0 in single-floor mode).</summary>
        public int CurrentFloor { get; private set; }

        /// <summary>Whether this runtime was initialized with multi-floor data.</summary>
        public bool IsMultiFloor => MultiFloorLayout != null;

        // Track which room each player is in
        private readonly Dictionary<int, int> _playerRooms = new();
        private readonly List<PuzzleBase> _puzzles = new();
        private int _nextPuzzleId;

        public StationRuntime(StationConfig config, StationLayout layout,
            AnomalySystem anomalySystem, RuleSystem ruleSystem,
            IAudioAdapter audioAdapter = null)
        {
            Config = config;
            Layout = layout;
            Anomalies = anomalySystem;
            Rules = ruleSystem;
            CurrentFloor = 0;
            Interactions = new InteractionManager();
            Audio = new AudioManager(audioAdapter ?? new NullAudioAdapter());

            // Visual systems
            PostProcess = new PostProcessManager();
            TerrorVisual = new TerrorVisualEffects(PostProcess);
            ScreenFx = new ScreenEffects();
        }

        // ----------------------------------------------------------------
        // Initialization
        // ----------------------------------------------------------------

        /// <summary>
        /// Initializes the runtime: injects anomalies, activates global rules,
        /// creates puzzles for eligible rooms.
        /// </summary>
        public void Initialize()
        {
            // Inject anomalies based on config intensity
            Anomalies.InjectForLayout(Layout);

            // Activate always-on rules
            Rules.ActivateRulesForContext(RuleContext.Always);

            // Create puzzles for eligible rooms
            CreatePuzzles();
        }

        /// <summary>
        /// Initializes the runtime with a multi-floor layout.
        /// Converts to StationLayout via adapter, validates, then initializes subsystems.
        /// </summary>
        public void InitializeMultiFloor(MultiFloorLayout multiFloorLayout)
        {
            if (multiFloorLayout == null)
                throw new System.ArgumentNullException(nameof(multiFloorLayout));

            // Validate the generated layout
            var validator = new StationValidator();
            var result = validator.Validate(multiFloorLayout);
            if (!result.IsValid)
            {
                string errors = string.Join("; ", result.Issues
                    .FindAll(i => i.Severity == ValidationSeverity.Error)
                    .ConvertAll(i => i.Message));
                throw new System.InvalidOperationException(
                    $"生成的布局无效: {errors}");
            }

            MultiFloorLayout = multiFloorLayout;
            CurrentFloor = 0;

            // Convert to StationLayout for existing subsystems
            Layout = MultiFloorAdapter.ToStationLayout(multiFloorLayout);

            // Initialize subsystems
            Initialize();
        }

        /// <summary>
        /// Switches to a different floor. Updates player tracking and triggers events.
        /// </summary>
        public void MoveToFloor(int floorIndex)
        {
            if (MultiFloorLayout == null)
                throw new System.InvalidOperationException("非多楼层模式，无法切换楼层");

            if (floorIndex < 0 || floorIndex >= MultiFloorLayout.FloorCount)
                throw new System.ArgumentOutOfRangeException(
                    nameof(floorIndex), $"楼层索引超出范围: {floorIndex}");

            int previousFloor = CurrentFloor;
            CurrentFloor = floorIndex;

            // Deactivate current room rules before switching
            Rules.DeactivateRoomRules();
        }

        // ----------------------------------------------------------------
        // Game loop
        // ----------------------------------------------------------------

        /// <summary>
        /// Per-frame update. Ticks audio and visual subsystems.
        /// Call from MonoBehaviour.Update().
        /// </summary>
        public void Update(float deltaTime)
        {
            Audio.Update(deltaTime);
            ScreenFx.Update(deltaTime);
        }

        /// <summary>
        /// Sets terror level (0-100) and updates visual effects accordingly.
        /// </summary>
        public void SetTerrorLevel(float level)
        {
            TerrorVisual.SetTerrorLevel(level);
        }

        /// <summary>
        /// Resets all runtime subsystems to initial state.
        /// </summary>
        public void ResetSubsystems()
        {
            Audio.Reset();
            TerrorVisual.Reset();
            ScreenFx.Cancel();
            PostProcess.Clear();
        }

        // ----------------------------------------------------------------
        // Player movement
        // ----------------------------------------------------------------

        /// <summary>
        /// Notifies that a player has entered a room.
        /// Triggers anomaly activation, rule activation, and events.
        /// </summary>
        public void OnPlayerEnterRoom(int playerActorId, int roomId)
        {
            var room = Layout.GetRoom(roomId);
            if (room == null) return;

            // Leave previous room
            if (_playerRooms.TryGetValue(playerActorId, out int prevRoomId) && prevRoomId != roomId)
            {
                OnPlayerLeaveRoom(playerActorId, prevRoomId);
            }

            _playerRooms[playerActorId] = roomId;

            // Activate room-specific rules
            Rules.ActivateRulesForRoomType(room.RoomType);

            // Activate dormant anomalies in this room
            Anomalies.ActivateInRoom(roomId);

            // Activate available puzzles in this room
            foreach (var puzzle in _puzzles.Where(p => p.RoomId == roomId && p.IsAvailable))
            {
                // Puzzle already available — no extra activation needed
            }

            EventBus.Publish(new PlayerRoomEvent(playerActorId, roomId, room.RoomType, true));
        }

        /// <summary>
        /// Notifies that a player has left a room.
        /// </summary>
        public void OnPlayerLeaveRoom(int playerActorId, int roomId)
        {
            var room = Layout.GetRoom(roomId);
            if (room == null) return;

            _playerRooms.Remove(playerActorId);

            // Deactivate room-specific rules if no players remain in room type
            bool anyoneInRoomType = _playerRooms.Values.Any(rid =>
            {
                var r = Layout.GetRoom(rid);
                return r != null && r.RoomType == room.RoomType;
            });

            if (!anyoneInRoomType)
            {
                Rules.DeactivateRoomRules();
            }

            EventBus.Publish(new PlayerRoomEvent(playerActorId, roomId, room.RoomType, false));
        }

        /// <summary>
        /// Gets the room a player is currently in, or -1.
        /// </summary>
        public int GetPlayerRoom(int playerActorId)
        {
            return _playerRooms.TryGetValue(playerActorId, out int roomId) ? roomId : -1;
        }

        // ----------------------------------------------------------------
        // Anomaly interaction
        // ----------------------------------------------------------------

        /// <summary>
        /// Player attempts to detect an anomaly in their current room.
        /// </summary>
        public bool DetectAnomaly(int playerActorId, int anomalyId)
        {
            var anomaly = Anomalies.GetAnomaly(anomalyId);
            if (anomaly == null) return false;

            int playerRoom = GetPlayerRoom(playerActorId);
            if (playerRoom != anomaly.RoomId) return false;

            return Anomalies.Detect(anomalyId);
        }

        /// <summary>
        /// Player attempts to resolve an anomaly.
        /// </summary>
        public bool ResolveAnomaly(int playerActorId, int anomalyId)
        {
            return Anomalies.Resolve(anomalyId, playerActorId);
        }

        // ----------------------------------------------------------------
        // Puzzle interaction
        // ----------------------------------------------------------------

        /// <summary>
        /// Gets puzzles in a specific room.
        /// </summary>
        public IEnumerable<PuzzleBase> GetPuzzlesInRoom(int roomId)
        {
            return _puzzles.Where(p => p.RoomId == roomId);
        }

        /// <summary>
        /// Attempts to solve a puzzle.
        /// </summary>
        public bool TrySolvePuzzle(int playerActorId, int puzzleId, string input)
        {
            var puzzle = _puzzles.FirstOrDefault(p => p.PuzzleId == puzzleId);
            if (puzzle == null) return false;

            return puzzle.TrySolve(playerActorId, input);
        }

        // ----------------------------------------------------------------
        // Rule violation
        // ----------------------------------------------------------------

        /// <summary>
        /// Reports a rule violation from a player's current room.
        /// </summary>
        public bool ReportRuleViolation(string ruleId, int playerActorId)
        {
            int roomId = GetPlayerRoom(playerActorId);
            return Rules.ReportViolation(ruleId, playerActorId, roomId);
        }

        // ----------------------------------------------------------------
        // Internals
        // ----------------------------------------------------------------

        private void CreatePuzzles()
        {
            // Create puzzles for rooms based on puzzle density
            int puzzleRoomCount = Mathf.Max(1,
                Mathf.RoundToInt(Layout.RoomCount * Config.puzzleDensity));

            var eligibleRooms = Layout.Rooms
                .Where(r => r.RoomType != RoomType.Exit)
                .OrderBy(r => r.RoomId)
                .Take(puzzleRoomCount)
                .ToList();

            foreach (var room in eligibleRooms)
            {
                // Alternate between puzzle types
                PuzzleBase puzzle = (_nextPuzzleId % 2 == 0)
                    ? CreateCodeLockPuzzle(room)
                    : CreateItemCollectionPuzzle(room);

                _puzzles.Add(puzzle);
                puzzle.Activate();
                _nextPuzzleId++;
            }
        }

        private PuzzleBase CreateCodeLockPuzzle(StationRoom room)
        {
            // Generate a 4-digit code
            string code = (_nextPuzzleId * 137 + 42 % 10000).ToString("D4");
            return new CodeLockPuzzle(_nextPuzzleId, room.RoomId, code, maxAttempts: 3);
        }

        private PuzzleBase CreateItemCollectionPuzzle(StationRoom room)
        {
            // Generate required items based on room type
            var items = room.RoomType switch
            {
                RoomType.Platform => new[] { "fuse_a", "fuse_b" },
                RoomType.Service => new[] { "wrench", "circuit_board" },
                _ => new[] { "keycard", "document" }
            };
            return new ItemCollectionPuzzle(_nextPuzzleId, room.RoomId, items);
        }
    }
}
