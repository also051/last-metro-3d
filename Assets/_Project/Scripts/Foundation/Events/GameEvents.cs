// ============================================================================
// GameEvents.cs — Last Metro Foundation
// ============================================================================
// Core event structs for cross-system communication via EventBus.
// All events are readonly structs (zero heap allocation, type-safe).
// Convention: PascalCase name ending in "Event", namespace LastMetro.Events.
// Convention: fields use int/enum, no string (avoids heap allocation).
// Convention: each struct <= 32 bytes.
//
// Usage:
//   EventBus.Publish(new GameStateChangedEvent(GameState.MainMenu, GameState.Playing));
//   EventBus.Subscribe<SanityChangedEvent>(evt => UpdateHUD(evt.NewSanity));
// ============================================================================

namespace LastMetro.Events
{
    /// <summary>
    /// Published when the global game state changes.
    /// Three events fire in order: StateExited → StateChanged → StateEntered.
    /// Size: 8 bytes (2 × int-sized enum).
    /// </summary>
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

    /// <summary>
    /// Published when a player's sanity value or tier changes.
    /// Size: 12 bytes (int + float + int-sized enum).
    /// </summary>
    public readonly struct SanityChangedEvent
    {
        public readonly int PlayerId;
        public readonly float NewSanity;
        public readonly SanityTier NewTier;

        public SanityChangedEvent(int playerId, float newSanity, SanityTier newTier)
        {
            PlayerId = playerId;
            NewSanity = newSanity;
            NewTier = newTier;
        }
    }

    /// <summary>
    /// Published when players enter a new station.
    /// Size: 8 bytes (2 × int).
    /// </summary>
    public readonly struct StationEnteredEvent
    {
        public readonly int StationIndex;
        public readonly int Difficulty;

        public StationEnteredEvent(int stationIndex, int difficulty)
        {
            StationIndex = stationIndex;
            Difficulty = difficulty;
        }
    }

    /// <summary>
    /// Published when players exit a station (complete or abandon).
    /// Size: 4 bytes (1 × int).
    /// </summary>
    public readonly struct StationExitedEvent
    {
        public readonly int StationIndex;

        public StationExitedEvent(int stationIndex)
        {
            StationIndex = stationIndex;
        }
    }

    /// <summary>
    /// Published when a player discovers a new rule (reads signage, finds fragment).
    /// Size: 8 bytes (2 × int).
    /// </summary>
    public readonly struct RuleDiscoveredEvent
    {
        public readonly int RuleIndex;
        public readonly int PlayerId;

        public RuleDiscoveredEvent(int ruleIndex, int playerId)
        {
            RuleIndex = ruleIndex;
            PlayerId = playerId;
        }
    }

    /// <summary>
    /// Published when a player violates a discovered rule.
    /// Size: 12 bytes (3 × int).
    /// </summary>
    public readonly struct RuleViolatedEvent
    {
        public readonly int RuleIndex;
        public readonly int PlayerId;
        public readonly int Severity;

        public RuleViolatedEvent(int ruleIndex, int playerId, int severity)
        {
            RuleIndex = ruleIndex;
            PlayerId = playerId;
            Severity = severity;
        }
    }

    /// <summary>
    /// Published when an entity transitions between states.
    /// Size: 12 bytes (int + 2 × int-sized enum).
    /// </summary>
    public readonly struct EntityStateChangedEvent
    {
        public readonly int EntityId;
        public readonly EntityState PreviousState;
        public readonly EntityState NewState;

        public EntityStateChangedEvent(int entityId, EntityState previousState, EntityState newState)
        {
            EntityId = entityId;
            PreviousState = previousState;
            NewState = newState;
        }
    }

    /// <summary>
    /// Published when an anomaly is detected or completes switching.
    /// Size: 8 bytes (int + int-sized enum).
    /// </summary>
    public readonly struct AnomalyDetectedEvent
    {
        public readonly int StationIndex;
        public readonly AnomalyState NewState;

        public AnomalyDetectedEvent(int stationIndex, AnomalyState newState)
        {
            StationIndex = stationIndex;
            NewState = newState;
        }
    }

    /// <summary>
    /// Published when a save operation completes successfully.
    /// Size: 4 bytes (1 × int-sized enum).
    /// </summary>
    public readonly struct SaveCompletedEvent
    {
        public readonly SaveDataType DataType;

        public SaveCompletedEvent(SaveDataType dataType)
        {
            DataType = dataType;
        }
    }

    /// <summary>
    /// Published when a load operation completes successfully.
    /// Size: 4 bytes (1 × int-sized enum).
    /// </summary>
    public readonly struct LoadCompletedEvent
    {
        public readonly SaveDataType DataType;

        public LoadCompletedEvent(SaveDataType dataType)
        {
            DataType = dataType;
        }
    }

    // ====================================================================
    // Player Events
    // ====================================================================

    /// <summary>
    /// Published when a player's stamina value changes.
    /// Size: 12 bytes (int + int + int).
    /// </summary>
    public readonly struct StaminaChangedEvent
    {
        public readonly int PlayerId;
        public readonly int CurrentStamina;  // Rounded to int for event
        public readonly int MaxStamina;

        public StaminaChangedEvent(int playerId, int currentStamina, int maxStamina)
        {
            PlayerId = playerId;
            CurrentStamina = currentStamina;
            MaxStamina = maxStamina;
        }
    }

    /// <summary>
    /// Published when a player's stamina is exhausted (reaches 0).
    /// Size: 4 bytes (1 × int).
    /// </summary>
    public readonly struct StaminaExhaustedEvent
    {
        public readonly int PlayerId;

        public StaminaExhaustedEvent(int playerId)
        {
            PlayerId = playerId;
        }
    }

    /// <summary>
    /// Published when a player starts interacting with an object.
    /// Size: 4 bytes (1 × int).
    /// </summary>
    public readonly struct InteractionStartedEvent
    {
        public readonly int PlayerId;

        public InteractionStartedEvent(int playerId)
        {
            PlayerId = playerId;
        }
    }

    /// <summary>
    /// Published when a player completes or cancels an interaction.
    /// Size: 4 bytes (1 × int).
    /// </summary>
    public readonly struct InteractionCompletedEvent
    {
        public readonly int PlayerId;

        public InteractionCompletedEvent(int playerId)
        {
            PlayerId = playerId;
        }
    }
}
