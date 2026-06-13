// ============================================================================
// EntityEvents.cs — Last Metro Foundation
// ============================================================================
// Entity event structs for cross-system communication via EventBus.
// All events are readonly structs.
// ============================================================================

using UnityEngine;

namespace LastMetro.Events.Entity
{
    /// <summary>
    /// Published when an entity spawns.
    /// </summary>
    public readonly struct EntitySpawnedEvent
    {
        public readonly int EntityId;
        public readonly EntityType Type;
        public readonly Vector3 Position;

        public EntitySpawnedEvent(int entityId, EntityType type, Vector3 position)
        {
            EntityId = entityId;
            Type = type;
            Position = position;
        }
    }

    /// <summary>
    /// Published when an entity despawns.
    /// </summary>
    public readonly struct EntityDespawnedEvent
    {
        public readonly int EntityId;

        public EntityDespawnedEvent(int entityId) => EntityId = entityId;
    }

    /// <summary>
    /// Published when an entity changes state.
    /// </summary>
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

    /// <summary>
    /// Published when an entity kills a player.
    /// </summary>
    public readonly struct EntityPlayerKilledEvent
    {
        public readonly int EntityId;
        public readonly int PlayerId;

        public EntityPlayerKilledEvent(int entityId, int playerId)
        {
            EntityId = entityId;
            PlayerId = playerId;
        }
    }

    /// <summary>
    /// Published when an entity gets near a player or attacks.
    /// </summary>
    public readonly struct EntityNearPlayerEvent
    {
        public readonly int EntityId;
        public readonly EntityType EntityType;
        public readonly float Distance;
        public readonly bool IsAttack;

        public EntityNearPlayerEvent(int entityId, EntityType entityType,
            float distance, bool isAttack = false)
        {
            EntityId = entityId;
            EntityType = entityType;
            Distance = distance;
            IsAttack = isAttack;
        }
    }
}
