// ============================================================================
// EntityManager.cs — Last Metro Core
// ============================================================================
// Manages entity spawning, tracking, and lifecycle in a running station.
// Coordinates with DifficultyManager for spawn scaling and StationRuntime
// for room-based spawn logic.
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using LastMetro.Events;
using LastMetro.Events.Entity;
using LastMetro.Foundation;
using LastMetro.Entities;
using LastMetro.Station;
using UnityEngine;

namespace LastMetro.Core
{
    /// <summary>
    /// Data for a tracked entity in the runtime.
    /// </summary>
    public class TrackedEntity
    {
        public int EntityId { get; }
        public EntityType Type { get; }
        public int SpawnRoomId { get; }
        public int CurrentRoomId { get; set; }
        public float SpawnTime { get; }
        public bool IsActive { get; set; }

        public TrackedEntity(int entityId, EntityType type, int spawnRoomId, float spawnTime)
        {
            EntityId = entityId;
            Type = type;
            SpawnRoomId = spawnRoomId;
            CurrentRoomId = spawnRoomId;
            SpawnTime = spawnTime;
            IsActive = true;
        }
    }

    /// <summary>
    /// Event published when an entity is spawned by the manager.
    /// </summary>
    public readonly struct EntitySpawnRequestedEvent
    {
        public readonly int EntityId;
        public readonly EntityType Type;
        public readonly int RoomId;
        public readonly float DifficultyMultiplier;

        public EntitySpawnRequestedEvent(int entityId, EntityType type, int roomId, float difficultyMultiplier)
        {
            EntityId = entityId;
            Type = type;
            RoomId = roomId;
            DifficultyMultiplier = difficultyMultiplier;
        }
    }

    /// <summary>
    /// Manages entity lifecycle during a station run.
    /// </summary>
    public class EntityManager
    {
        private readonly StationConfig _config;
        private readonly DifficultyManager _difficulty;
        private readonly Dictionary<int, TrackedEntity> _entities = new();
        private readonly Dictionary<int, List<int>> _roomEntities = new();
        private int _nextEntityId;
        private float _nextSpawnTime;
        private readonly System.Func<float> _getTime;
        private readonly System.Func<int, bool> _canSpawnInRoom;

        /// <summary>
        /// Creates an EntityManager.
        /// </summary>
        /// <param name="config">Station config for spawn parameters.</param>
        /// <param name="difficulty">Difficulty manager for scaling.</param>
        /// <param name="getTime">Time source (injectable for testing).</param>
        /// <param name="canSpawnInRoom">Predicate to check if room is eligible for spawning.</param>
        public EntityManager(StationConfig config, DifficultyManager difficulty,
            System.Func<float> getTime = null,
            System.Func<int, bool> canSpawnInRoom = null)
        {
            _config = config;
            _difficulty = difficulty;
            _getTime = getTime ?? (() => Time.time);
            _canSpawnInRoom = canSpawnInRoom ?? (_ => true);
        }

        // ----------------------------------------------------------------
        // Query
        // ----------------------------------------------------------------

        /// <summary>All tracked entities.</summary>
        public IReadOnlyDictionary<int, TrackedEntity> Entities => _entities;

        /// <summary>Number of active entities.</summary>
        public int ActiveCount => _entities.Values.Count(e => e.IsActive);

        /// <summary>Max simultaneous entities.</summary>
        public int MaxEntities => Mathf.RoundToInt(_config.maxEntities * _difficulty.GetEntityCountMultiplier());

        /// <summary>Gets a tracked entity by ID.</summary>
        public TrackedEntity GetEntity(int entityId)
        {
            _entities.TryGetValue(entityId, out var e);
            return e;
        }

        /// <summary>Gets entity IDs in a specific room.</summary>
        public IReadOnlyList<int> GetEntitiesInRoom(int roomId)
        {
            return _roomEntities.TryGetValue(roomId, out var list)
                ? list.AsReadOnly()
                : System.Array.Empty<int>();
        }

        // ----------------------------------------------------------------
        // Spawning
        // ----------------------------------------------------------------

        /// <summary>
        /// Tries to spawn an entity in a specific room.
        /// Returns the TrackedEntity if successful, null if at capacity.
        /// </summary>
        public TrackedEntity TrySpawn(EntityType type, int roomId)
        {
            if (ActiveCount >= MaxEntities) return null;
            if (!_canSpawnInRoom(roomId)) return null;

            var entity = new TrackedEntity(_nextEntityId++, type, roomId, _getTime());
            _entities[entity.EntityId] = entity;

            if (!_roomEntities.ContainsKey(roomId))
                _roomEntities[roomId] = new List<int>();
            _roomEntities[roomId].Add(entity.EntityId);

            float diffMultiplier = _difficulty.GetEntitySpeedMultiplier();
            EventBus.Publish(new EntitySpawnRequestedEvent(entity.EntityId, type, roomId, diffMultiplier));

            return entity;
        }

        /// <summary>
        /// Spawns a random entity type in a room, weighted by config.
        /// </summary>
        public TrackedEntity TrySpawnRandom(int roomId, System.Random rng = null)
        {
            rng ??= new System.Random();
            var types = System.Enum.GetValues(typeof(EntityType));
            var type = (EntityType)types.GetValue(rng.Next(types.Length));
            return TrySpawn(type, roomId);
        }

        /// <summary>
        /// Checks if it's time for a scheduled spawn and spawns if eligible.
        /// Returns the spawned entity or null.
        /// </summary>
        public TrackedEntity TryScheduledSpawn(int roomId, System.Random rng = null)
        {
            float now = _getTime();
            if (now < _nextSpawnTime) return null;

            // Calculate next spawn interval
            float baseInterval = 30f / _config.entitySpawnRate;
            float scaledInterval = baseInterval / _difficulty.GetEntityCountMultiplier();
            _nextSpawnTime = now + scaledInterval;

            return TrySpawnRandom(roomId, rng);
        }

        // ----------------------------------------------------------------
        // Lifecycle
        // ----------------------------------------------------------------

        /// <summary>
        /// Despawns an entity. Removes from tracking.
        /// </summary>
        public bool Despawn(int entityId)
        {
            if (!_entities.TryGetValue(entityId, out var entity))
                return false;

            entity.IsActive = false;

            if (_roomEntities.TryGetValue(entity.CurrentRoomId, out var list))
            {
                list.Remove(entityId);
                if (list.Count == 0)
                    _roomEntities.Remove(entity.CurrentRoomId);
            }

            return true;
        }

        /// <summary>
        /// Moves an entity to a different room.
        /// </summary>
        public bool MoveEntity(int entityId, int newRoomId)
        {
            if (!_entities.TryGetValue(entityId, out var entity))
                return false;

            int oldRoom = entity.CurrentRoomId;
            entity.CurrentRoomId = newRoomId;

            if (_roomEntities.TryGetValue(oldRoom, out var oldList))
            {
                oldList.Remove(entityId);
                if (oldList.Count == 0)
                    _roomEntities.Remove(oldRoom);
            }

            if (!_roomEntities.ContainsKey(newRoomId))
                _roomEntities[newRoomId] = new List<int>();
            _roomEntities[newRoomId].Add(entityId);

            return true;
        }

        /// <summary>
        /// Despawns all entities. Called when floor ends.
        /// </summary>
        public void DespawnAll()
        {
            foreach (var entity in _entities.Values)
                entity.IsActive = false;

            _entities.Clear();
            _roomEntities.Clear();
        }

        // ----------------------------------------------------------------
        // Entity killed event handler
        // ----------------------------------------------------------------

        /// <summary>
        /// Handles entity kill/despawn events from EventBus.
        /// </summary>
        public void OnEntityDespawned(int entityId)
        {
            Despawn(entityId);
        }

        /// <summary>
        /// Handles entity-kill-player event (entity attacked, then despawns).
        /// </summary>
        public void OnEntityAttacked(int entityId)
        {
            Despawn(entityId);
        }
    }
}
