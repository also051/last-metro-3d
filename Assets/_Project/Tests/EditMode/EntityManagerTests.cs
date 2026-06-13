// ============================================================================
// EntityManagerTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for EntityManager entity lifecycle management.
// Run via Unity Test Runner (EditMode).
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using LastMetro.Core;
using LastMetro.Station;
using LastMetro.Events;
using LastMetro.Events.Entity;
using LastMetro.Foundation;

namespace LastMetro.Tests
{
    [TestFixture]
    public class EntityManagerTests
    {
        private StationConfig _config;
        private DifficultyManager _difficulty;
        private EntityManager _manager;
        private float _mockTime;

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
            _mockTime = 0f;

            _config = ScriptableObject.CreateInstance<StationConfig>();
            _config.maxEntities = 4;
            _config.entitySpawnRate = 1.0f;

            _difficulty = new DifficultyManager();
            _difficulty.SetFloor(0);

            _manager = new EntityManager(_config, _difficulty,
                getTime: () => _mockTime,
                canSpawnInRoom: _ => true);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
        }

        // ----------------------------------------------------------------
        // TC-01: TrySpawn creates entity
        // ----------------------------------------------------------------

        [Test]
        public void TrySpawn_CreatesEntity()
        {
            var entity = _manager.TrySpawn(EntityType.Watcher, 0);

            Assert.IsNotNull(entity);
            Assert.AreEqual(EntityType.Watcher, entity.Type);
            Assert.AreEqual(0, entity.SpawnRoomId);
            Assert.IsTrue(entity.IsActive);
        }

        // ----------------------------------------------------------------
        // TC-02: TrySpawn at capacity returns null
        // ----------------------------------------------------------------

        [Test]
        public void TrySpawn_AtCapacity_ReturnsNull()
        {
            for (int i = 0; i < _config.maxEntities; i++)
                _manager.TrySpawn(EntityType.Watcher, i);

            var extra = _manager.TrySpawn(EntityType.Mimic, 99);
            Assert.IsNull(extra);
        }

        // ----------------------------------------------------------------
        // TC-03: ActiveCount tracks correctly
        // ----------------------------------------------------------------

        [Test]
        public void ActiveCount_TracksCorrectly()
        {
            Assert.AreEqual(0, _manager.ActiveCount);

            _manager.TrySpawn(EntityType.Watcher, 0);
            Assert.AreEqual(1, _manager.ActiveCount);

            _manager.TrySpawn(EntityType.Mimic, 1);
            Assert.AreEqual(2, _manager.ActiveCount);
        }

        // ----------------------------------------------------------------
        // TC-04: Despawn removes entity
        // ----------------------------------------------------------------

        [Test]
        public void Despawn_RemovesEntity()
        {
            var entity = _manager.TrySpawn(EntityType.Watcher, 0);
            Assert.IsTrue(_manager.Despawn(entity.EntityId));

            Assert.AreEqual(0, _manager.ActiveCount);
            Assert.IsFalse(entity.IsActive);
        }

        // ----------------------------------------------------------------
        // TC-05: Despawn nonexistent returns false
        // ----------------------------------------------------------------

        [Test]
        public void Despawn_Nonexistent_ReturnsFalse()
        {
            Assert.IsFalse(_manager.Despawn(999));
        }

        // ----------------------------------------------------------------
        // TC-06: GetEntity returns correct entity
        // ----------------------------------------------------------------

        [Test]
        public void GetEntity_ReturnsCorrect()
        {
            var entity = _manager.TrySpawn(EntityType.Hunter, 0);
            var found = _manager.GetEntity(entity.EntityId);

            Assert.AreSame(entity, found);
        }

        [Test]
        public void GetEntity_NotFound_ReturnsNull()
        {
            Assert.IsNull(_manager.GetEntity(999));
        }

        // ----------------------------------------------------------------
        // TC-07: GetEntitiesInRoom filters correctly
        // ----------------------------------------------------------------

        [Test]
        public void GetEntitiesInRoom_FiltersCorrectly()
        {
            _manager.TrySpawn(EntityType.Watcher, 0);
            _manager.TrySpawn(EntityType.Mimic, 0);
            _manager.TrySpawn(EntityType.Hunter, 1);

            var inRoom0 = _manager.GetEntitiesInRoom(0);
            var inRoom1 = _manager.GetEntitiesInRoom(1);

            Assert.AreEqual(2, inRoom0.Count);
            Assert.AreEqual(1, inRoom1.Count);
        }

        // ----------------------------------------------------------------
        // TC-08: MoveEntity changes room
        // ----------------------------------------------------------------

        [Test]
        public void MoveEntity_ChangesRoom()
        {
            var entity = _manager.TrySpawn(EntityType.Watcher, 0);
            Assert.IsTrue(_manager.MoveEntity(entity.EntityId, 2));

            Assert.AreEqual(2, entity.CurrentRoomId);
            Assert.AreEqual(0, _manager.GetEntitiesInRoom(0).Count);
            Assert.AreEqual(1, _manager.GetEntitiesInRoom(2).Count);
        }

        // ----------------------------------------------------------------
        // TC-09: MoveEntity nonexistent returns false
        // ----------------------------------------------------------------

        [Test]
        public void MoveEntity_Nonexistent_ReturnsFalse()
        {
            Assert.IsFalse(_manager.MoveEntity(999, 0));
        }

        // ----------------------------------------------------------------
        // TC-10: DespawnAll clears everything
        // ----------------------------------------------------------------

        [Test]
        public void DespawnAll_ClearsAll()
        {
            _manager.TrySpawn(EntityType.Watcher, 0);
            _manager.TrySpawn(EntityType.Mimic, 1);
            _manager.TrySpawn(EntityType.Hunter, 2);

            _manager.DespawnAll();

            Assert.AreEqual(0, _manager.ActiveCount);
            Assert.AreEqual(0, _manager.Entities.Count);
        }

        // ----------------------------------------------------------------
        // TC-11: TrySpawn publishes event
        // ----------------------------------------------------------------

        [Test]
        public void TrySpawn_PublishesEvent()
        {
            EntitySpawnRequestedEvent received = default;
            EventBus.Subscribe<EntitySpawnRequestedEvent>(evt => received = evt);

            _manager.TrySpawn(EntityType.Watcher, 3);

            Assert.AreEqual(EntityType.Watcher, received.Type);
            Assert.AreEqual(3, received.RoomId);
            Assert.Greater(received.DifficultyMultiplier, 0f);
        }

        // ----------------------------------------------------------------
        // TC-12: TrySpawnRandom works
        // ----------------------------------------------------------------

        [Test]
        public void TrySpawnRandom_Works()
        {
            var rng = new System.Random(42);
            var entity = _manager.TrySpawnRandom(0, rng);

            Assert.IsNotNull(entity);
            Assert.IsTrue(System.Enum.IsDefined(typeof(EntityType), entity.Type));
        }

        // ----------------------------------------------------------------
        // TC-13: TryScheduledSpawn respects timing
        // ----------------------------------------------------------------

        [Test]
        public void TryScheduledSpawn_RespectsTiming()
        {
            // First spawn should work (nextSpawnTime = 0)
            var first = _manager.TryScheduledSpawn(0);
            Assert.IsNotNull(first);

            // Immediate second should fail (still in cooldown)
            var second = _manager.TryScheduledSpawn(0);
            Assert.IsNull(second);

            // After time passes, should work
            _mockTime = 100f;
            var third = _manager.TryScheduledSpawn(0);
            Assert.IsNotNull(third);
        }

        // ----------------------------------------------------------------
        // TC-14: OnEntityDespawned handler
        // ----------------------------------------------------------------

        [Test]
        public void OnEntityDespawned_RemovesEntity()
        {
            var entity = _manager.TrySpawn(EntityType.Watcher, 0);
            _manager.OnEntityDespawned(entity.EntityId);

            Assert.AreEqual(0, _manager.ActiveCount);
        }

        // ----------------------------------------------------------------
        // TC-15: OnEntityAttacked handler
        // ----------------------------------------------------------------

        [Test]
        public void OnEntityAttacked_RemovesEntity()
        {
            var entity = _manager.TrySpawn(EntityType.Watcher, 0);
            _manager.OnEntityAttacked(entity.EntityId);

            Assert.AreEqual(0, _manager.ActiveCount);
        }

        // ----------------------------------------------------------------
        // TC-16: canSpawnInRoom predicate blocks spawn
        // ----------------------------------------------------------------

        [Test]
        public void CanSpawnInRoom_BlocksSpawn()
        {
            var restricted = new EntityManager(_config, _difficulty,
                getTime: () => _mockTime,
                canSpawnInRoom: roomId => roomId != 5);

            var entity = restricted.TrySpawn(EntityType.Watcher, 5);
            Assert.IsNull(entity);

            var entity2 = restricted.TrySpawn(EntityType.Watcher, 0);
            Assert.IsNotNull(entity2);
        }

        // ----------------------------------------------------------------
        // TC-17: MaxEntities scales with difficulty
        // ----------------------------------------------------------------

        [Test]
        public void MaxEntities_ScalesWithDifficulty()
        {
            var easyManager = new EntityManager(_config, new DifficultyManager());

            var hardDiff = new DifficultyManager();
            hardDiff.SetFloor(10);
            var hardManager = new EntityManager(_config, hardDiff);

            Assert.Less(easyManager.MaxEntities, hardManager.MaxEntities);
        }

        // ----------------------------------------------------------------
        // TC-18: Entity IDs are sequential
        // ----------------------------------------------------------------

        [Test]
        public void EntityIds_AreSequential()
        {
            var e0 = _manager.TrySpawn(EntityType.Watcher, 0);
            var e1 = _manager.TrySpawn(EntityType.Mimic, 0);
            var e2 = _manager.TrySpawn(EntityType.Hunter, 0);

            Assert.AreEqual(0, e0.EntityId);
            Assert.AreEqual(1, e1.EntityId);
            Assert.AreEqual(2, e2.EntityId);
        }
    }
}
