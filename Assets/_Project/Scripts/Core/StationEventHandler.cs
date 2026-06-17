// ============================================================================
// StationEventHandler.cs — Last Metro Core
// ============================================================================
// Bridges station-level events to gameplay systems:
//   - Room enter/leave → ambient switching
//   - Anomaly detection → terror + sanity
//   - Puzzle completion → score + progress
//   - Rule violation → consequences
//   - Entity kill → run fail condition
//
// Decouples the station layer (generators, anomalies, rules) from
// the gameplay layer (sanity, terror, scoring).
// ============================================================================

using System;
using LastMetro.Audio;
using LastMetro.Events.Audio;
using LastMetro.Events.Entity;
using LastMetro.Foundation;

namespace LastMetro.Core
{
    // ── Station → Gameplay events ────────────────────────────────────

    public readonly struct RoomEnteredEvent
    {
        public readonly int RoomIndex;
        public readonly string RoomType;
        public readonly bool HasAnomaly;

        public RoomEnteredEvent(int roomIndex, string roomType, bool hasAnomaly)
        {
            RoomIndex = roomIndex;
            RoomType = roomType;
            HasAnomaly = hasAnomaly;
        }
    }

    public readonly struct PuzzleCompletedEvent
    {
        public readonly int PuzzleIndex;
        public readonly string PuzzleType;
        public readonly int ScoreAwarded;
        public readonly float TimeTaken;

        public PuzzleCompletedEvent(int puzzleIndex, string puzzleType, int scoreAwarded, float timeTaken)
        {
            PuzzleIndex = puzzleIndex;
            PuzzleType = puzzleType;
            ScoreAwarded = scoreAwarded;
            TimeTaken = timeTaken;
        }
    }

    public readonly struct RuleViolationEvent
    {
        public readonly string RuleId;
        public readonly string Consequence;
        public readonly float Severity;

        public RuleViolationEvent(string ruleId, string consequence, float severity)
        {
            RuleId = ruleId;
            Consequence = consequence;
            Severity = severity;
        }
    }

    /// <summary>
    /// Handles station events and routes them to appropriate gameplay systems.
    /// </summary>
    public class StationEventHandler
    {
        private readonly RunManager _runManager;
        private readonly SanitySystem _sanitySystem;
        private readonly TerrorDirector _terrorDirector;
        private readonly DifficultyManager _difficultyManager;

        // Terror contribution tracking for room-based sources
        private bool _inAnomalyRoom;

        public StationEventHandler(RunManager runManager, SanitySystem sanitySystem,
            TerrorDirector terrorDirector, DifficultyManager difficultyManager)
        {
            _runManager = runManager ?? throw new ArgumentNullException(nameof(runManager));
            _sanitySystem = sanitySystem ?? throw new ArgumentNullException(nameof(sanitySystem));
            _terrorDirector = terrorDirector ?? throw new ArgumentNullException(nameof(terrorDirector));
            _difficultyManager = difficultyManager ?? throw new ArgumentNullException(nameof(difficultyManager));
        }

        // ── Room events ──────────────────────────────────────────────

        /// <summary>
        /// Handle player entering a room.
        /// </summary>
        public void OnRoomEntered(int roomIndex, string roomType, bool hasAnomaly)
        {
            if (_runManager.Phase != RunPhase.Playing) return;

            _inAnomalyRoom = hasAnomaly;

            // Anomaly room → darkness terror
            if (hasAnomaly)
            {
                _terrorDirector.SetContribution(TerrorSource.Darkness, 15f);
                // Entering anomaly room → small sanity drain
                float multiplier = _difficultyManager.GetSanityDrainMultiplier();
                _sanitySystem.OnAnomaly(multiplier * 0.5f);
            }

            EventBus.Publish(new RoomEnteredEvent(roomIndex, roomType, hasAnomaly));
        }

        /// <summary>
        /// Handle player leaving a room.
        /// </summary>
        public void OnRoomLeft(int roomIndex)
        {
            if (_inAnomalyRoom)
            {
                _terrorDirector.ClearContribution(TerrorSource.Darkness);
                _inAnomalyRoom = false;
            }
        }

        // ── Puzzle events ────────────────────────────────────────────

        /// <summary>
        /// Handle puzzle completion: award score, update run stats.
        /// </summary>
        public void OnPuzzleCompleted(int puzzleIndex, string puzzleType, int baseScore, float timeTaken)
        {
            if (_runManager.Phase != RunPhase.Playing) return;

            // Scale score by difficulty
            float multiplier = _difficultyManager.GetPuzzleComplexityMultiplier();
            int finalScore = (int)(baseScore * multiplier);

            _runManager.AddScore(finalScore, $"puzzle_{puzzleType}");
            _runManager.Data.PuzzlesSolved++;

            // Sanity recovery for solving puzzles
            _sanitySystem.OnPuzzleSolved();

            EventBus.Publish(new PuzzleCompletedEvent(puzzleIndex, puzzleType, finalScore, timeTaken));
        }

        // ── Rule events ──────────────────────────────────────────────

        /// <summary>
        /// Handle rule violation: apply consequence.
        /// </summary>
        public void OnRuleViolated(string ruleId, string consequence, float severity)
        {
            if (_runManager.Phase != RunPhase.Playing) return;

            // Severity-based sanity penalty
            float multiplier = _difficultyManager.GetSanityDrainMultiplier() * severity;
            _sanitySystem.OnRuleViolation(multiplier);

            // High severity → terror spike
            if (severity > 0.7f)
                _terrorDirector.SetContribution(TerrorSource.Event, severity * 30f);

            EventBus.Publish(new RuleViolationEvent(ruleId, consequence, severity));
        }

        // ── Entity kill ──────────────────────────────────────────────

        /// <summary>
        /// Handle entity killing a player.
        /// </summary>
        public void OnEntityKillPlayer(int entityId, int playerId)
        {
            if (_runManager.Phase != RunPhase.Playing) return;

            _runManager.Data.PlayerDeaths++;

            // Sanity collapse on death
            _sanitySystem.OnPlayerDeath();

            // Check if run should fail (all players dead, etc.)
            // For now, just track the death
        }

        // ── Queries ──────────────────────────────────────────────────

        /// <summary>
        /// Check if player is currently in an anomaly room.
        /// </summary>
        public bool IsInAnomalyRoom => _inAnomalyRoom;
    }
}
