// ============================================================================
// EntityConfigTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for EntityConfig and EntityEvents.
// Run via Unity Test Runner (EditMode).
// ============================================================================

using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using LastMetro.Entities;
using LastMetro.Events;
using LastMetro.Events.Entity;
using LastMetro.Foundation;

namespace LastMetro.Tests
{
    [TestFixture]
    public class EntityConfigTests
    {
        private EntityConfig _config;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<EntityConfig>();
            EventBus.ResetForTesting();
        }

        [TearDown]
        public void TearDown()
        {
            if (_config != null)
                UnityEngine.Object.DestroyImmediate(_config);
        }

        // ----------------------------------------------------------------
        // EntityConfig Default Values
        // ----------------------------------------------------------------

        [Test]
        public void DefaultValues_BaseSpeed()
        {
            Assert.AreEqual(2.5f, _config.BaseSpeed, 0.001f);
        }

        [Test]
        public void DefaultValues_IntensitySpeedMultiplier()
        {
            Assert.AreEqual(1.5f, _config.IntensitySpeedMultiplier, 0.001f);
        }

        [Test]
        public void DefaultValues_AttackRange()
        {
            Assert.AreEqual(1.5f, _config.AttackRange, 0.001f);
        }

        [Test]
        public void DefaultValues_AttackDuration()
        {
            Assert.AreEqual(0.5f, _config.AttackDuration, 0.001f);
        }

        [Test]
        public void DefaultValues_DespawnDuration()
        {
            Assert.AreEqual(1.0f, _config.DespawnDuration, 0.001f);
        }

        [Test]
        public void DefaultValues_SpawnMinDistance()
        {
            Assert.AreEqual(10f, _config.SpawnMinDistance, 0.001f);
        }

        [Test]
        public void DefaultValues_MaxConcurrent()
        {
            Assert.AreEqual(2, _config.MaxConcurrent);
        }

        [Test]
        public void DefaultValues_GazeFOV()
        {
            Assert.AreEqual(60f, _config.GazeFOV, 0.001f);
        }

        [Test]
        public void DefaultValues_GazeMaxDistance()
        {
            Assert.AreEqual(30f, _config.GazeMaxDistance, 0.001f);
        }

        [Test]
        public void DefaultValues_CrouchFOVMultiplier()
        {
            Assert.AreEqual(0.67f, _config.CrouchFOVMultiplier, 0.001f);
        }

        // ----------------------------------------------------------------
        // GetSpeed with intensity scaling
        // ----------------------------------------------------------------

        [Test]
        public void GetSpeed_ZeroIntensity_ReturnsBaseSpeed()
        {
            Assert.AreEqual(2.5f, _config.GetSpeed(0f), 0.001f);
        }

        [Test]
        public void GetSpeed_MaxIntensity_ReturnsScaledSpeed()
        {
            // 2.5 * 1.5 = 3.75
            Assert.AreEqual(3.75f, _config.GetSpeed(1f), 0.001f);
        }

        [Test]
        public void GetSpeed_HalfIntensity_ReturnsMidSpeed()
        {
            // 2.5 * lerp(1, 1.5, 0.5) = 2.5 * 1.25 = 3.125
            Assert.AreEqual(3.125f, _config.GetSpeed(0.5f), 0.001f);
        }

        // ----------------------------------------------------------------
        // GetFOV with crouching
        // ----------------------------------------------------------------

        [Test]
        public void GetFOV_Standing_ReturnsBaseFOV()
        {
            Assert.AreEqual(60f, _config.GetFOV(false), 0.001f);
        }

        [Test]
        public void GetFOV_Crouching_ReturnsReducedFOV()
        {
            // 60 * 0.67 = 40.2
            Assert.AreEqual(40.2f, _config.GetFOV(true), 0.01f);
        }

        // ----------------------------------------------------------------
        // EntityEvents
        // ----------------------------------------------------------------

        private static readonly Type[] EntityEventTypes = new[]
        {
            typeof(EntitySpawnedEvent),
            typeof(EntityDespawnedEvent),
            typeof(EntityStateChangedEvent),
            typeof(EntityPlayerKilledEvent),
            typeof(EntityNearPlayerEvent)
        };

        [Test]
        public void AllEntityEventTypes_Exist()
        {
            Assert.AreEqual(5, EntityEventTypes.Length);
            foreach (var type in EntityEventTypes)
            {
                Assert.IsTrue(type.IsValueType, $"{type.Name} must be a struct");
            }
        }

        [Test]
        public void AllEntityEventStructs_AreReadonly()
        {
            foreach (var type in EntityEventTypes)
            {
                var fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance);
                foreach (var field in fields)
                {
                    Assert.IsTrue(field.IsInitOnly,
                        $"{type.Name}.{field.Name} must be readonly");
                }
            }
        }

        [Test]
        public void EntitySpawnedEvent_ConstructsCorrectly()
        {
            var evt = new EntitySpawnedEvent(1, EntityType.Watcher, new Vector3(1, 2, 3));

            Assert.AreEqual(1, evt.EntityId);
            Assert.AreEqual(EntityType.Watcher, evt.Type);
            Assert.AreEqual(new Vector3(1, 2, 3), evt.Position);
        }

        [Test]
        public void EntityDespawnedEvent_ConstructsCorrectly()
        {
            var evt = new EntityDespawnedEvent(5);
            Assert.AreEqual(5, evt.EntityId);
        }

        [Test]
        public void EntityStateChangedEvent_ConstructsCorrectly()
        {
            var evt = new EntityStateChangedEvent(1, Events.EntityState.Hunting, Events.EntityState.Frozen);

            Assert.AreEqual(1, evt.EntityId);
            Assert.AreEqual(Events.EntityState.Hunting, evt.OldState);
            Assert.AreEqual(Events.EntityState.Frozen, evt.NewState);
        }

        [Test]
        public void EntityPlayerKilledEvent_ConstructsCorrectly()
        {
            var evt = new EntityPlayerKilledEvent(1, 3);
            Assert.AreEqual(1, evt.EntityId);
            Assert.AreEqual(3, evt.PlayerId);
        }

        [Test]
        public void EntityNearPlayerEvent_ConstructsCorrectly()
        {
            var evt = new EntityNearPlayerEvent(1, EntityType.Watcher, 5.5f, true);
            Assert.AreEqual(1, evt.EntityId);
            Assert.AreEqual(EntityType.Watcher, evt.EntityType);
            Assert.AreEqual(5.5f, evt.Distance, 0.001f);
            Assert.IsTrue(evt.IsAttack);
        }

        [Test]
        public void EventBus_PublishSubscribe_EntityEvents()
        {
            int callCount = 0;
            EntitySpawnedEvent received = default;

            EventBus.Subscribe<EntitySpawnedEvent>(evt =>
            {
                callCount++;
                received = evt;
            });

            EventBus.Publish(new EntitySpawnedEvent(1, EntityType.Watcher, Vector3.zero));

            Assert.AreEqual(1, callCount);
            Assert.AreEqual(1, received.EntityId);
            Assert.AreEqual(EntityType.Watcher, received.Type);
        }

        // ----------------------------------------------------------------
        // EntityType enum
        // ----------------------------------------------------------------

        [Test]
        public void EntityType_HasCorrectValues()
        {
            Assert.AreEqual(0, (int)EntityType.Watcher);
            Assert.AreEqual(1, (int)EntityType.Mimic);
            Assert.AreEqual(2, (int)EntityType.Hunter);
        }
    }
}
