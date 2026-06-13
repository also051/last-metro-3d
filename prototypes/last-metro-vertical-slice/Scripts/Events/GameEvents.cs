// VERTICAL SLICE - NOT FOR PRODUCTION
// Validation Question: Can we build a complete [enter→explore→escape] loop?
// Date: 2026-06-12

using UnityEngine;

namespace LastMetro.Events
{
    // === Game State Events ===

    public readonly struct GameStateChangedEvent
    {
        public readonly GameState PreviousState;
        public readonly GameState NewState;

        public GameStateChangedEvent(GameState previous, GameState newState)
        {
            PreviousState = previous;
            NewState = newState;
        }
    }

    // === Player Events ===

    public readonly struct PlayerInteractEvent
    {
        public readonly int PlayerId;
        public readonly GameObject Target;

        public PlayerInteractEvent(int playerId, GameObject target)
        {
            PlayerId = playerId;
            Target = target;
        }
    }

    public readonly struct SanityChangedEvent
    {
        public readonly float NewSanity;
        public readonly SanityTier NewTier;

        public SanityChangedEvent(float sanity, SanityTier tier)
        {
            NewSanity = sanity;
            NewTier = tier;
        }
    }

    // === Rule System Events ===

    public readonly struct RuleDiscoveredEvent
    {
        public readonly int RuleId;
        public readonly string RuleText;

        public RuleDiscoveredEvent(int ruleId, string ruleText)
        {
            RuleId = ruleId;
            RuleText = ruleText;
        }
    }

    public readonly struct RuleViolatedEvent
    {
        public readonly int RuleId;
        public readonly RuleSeverity Severity;

        public RuleViolatedEvent(int ruleId, RuleSeverity severity)
        {
            RuleId = ruleId;
            Severity = severity;
        }
    }

    // === Entity Events ===

    public readonly struct EntityStateChangedEvent
    {
        public readonly int EntityId;
        public readonly EntityState OldState;
        public readonly EntityState NewState;

        public EntityStateChangedEvent(int entityId, EntityState oldState, EntityState newState)
        {
            EntityId = entityId;
            OldState = oldState;
            NewState = newState;
        }
    }

    public readonly struct EntityGazeDetectedEvent
    {
        public readonly int EntityId;
        public readonly int PlayerId;

        public EntityGazeDetectedEvent(int entityId, int playerId)
        {
            EntityId = entityId;
            PlayerId = playerId;
        }
    }

    // === Anomaly Events ===

    public readonly struct AnomalyDetectedEvent
    {
        public readonly int AnomalyId;
        public readonly AnomalyType Type;

        public AnomalyDetectedEvent(int anomalyId, AnomalyType type)
        {
            AnomalyId = anomalyId;
            Type = type;
        }
    }

    public readonly struct AnomalyStateChangedEvent
    {
        public readonly AnomalyState NewState;

        public AnomalyStateChangedEvent(AnomalyState newState)
        {
            NewState = newState;
        }
    }

    // === Run Flow Events ===

    public readonly struct StationEnteredEvent
    {
        public readonly int StationIndex;
        public readonly string StationName;

        public StationEnteredEvent(int stationIndex, string stationName)
        {
            StationIndex = stationIndex;
            StationName = stationName;
        }
    }

    public readonly struct StationExitedEvent
    {
        public readonly int StationIndex;
        public readonly bool Success;

        public StationExitedEvent(int stationIndex, bool success)
        {
            StationIndex = stationIndex;
            Success = success;
        }
    }

    public readonly struct RunCompletedEvent
    {
        public readonly bool Victory;

        public RunCompletedEvent(bool victory)
        {
            Victory = victory;
        }
    }

    // === Enums ===

    public enum GameState
    {
        None,
        MainMenu,
        Loading,
        Playing,
        Paused,
        GameOver,
        Victory
    }

    public enum SanityTier
    {
        Normal,      // 100-70
        Disturbed,   // 70-40
        Unstable,    // 40-20
        Collapsed    // 20-0
    }

    public enum RuleSeverity
    {
        Warning,
        Danger,
        Critical,
        Fatal
    }

    public enum EntityState
    {
        Idle,
        Patrol,
        Alert,
        Chasing,
        Attacking,
        Frozen,
        Despawned
    }

    public enum AnomalyType
    {
        Environmental,
        Visual,
        Audio,
        Rule
    }

    public enum AnomalyState
    {
        Dormant,
        Active,
        Triggered
    }
}
