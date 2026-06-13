// ============================================================================
// WatcherAITests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for WatcherAI (target selection, gaze, attack, spawn points).
// Run via Unity Test Runner (EditMode).
// ============================================================================

using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using LastMetro.Entities;
using LastMetro.Entities.States;
using LastMetro.Events;
using LastMetro.Events.Entity;
using LastMetro.Foundation;

namespace LastMetro.Tests
{
    /// <summary>
    /// Mock navigation adapter for testing.
    /// </summary>
    public class MockNavigationAdapter : INavigationAdapter
    {
        public Vector3 LastDestination { get; private set; }
        public int SetDestinationCount { get; private set; }
        public bool IsStopped { get; private set; }
        public bool HasReachedDestination { get; set; }
        public float RemainingDistance { get; set; }
        public float Speed { get; set; }

        public void SetDestination(Vector3 target)
        {
            LastDestination = target;
            SetDestinationCount++;
            IsStopped = false;
        }

        public void Stop() => IsStopped = true;
        public void Resume() => IsStopped = false;
    }

    [TestFixture]
    public class WatcherAITests
    {
        private GameObject _go;
        private WatcherAI _watcher;
        private EntityConfig _config;
        private MockNavigationAdapter _nav;

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
            _go = new GameObject("Watcher");
            _watcher = _go.AddComponent<WatcherAI>();
            _config = ScriptableObject.CreateInstance<EntityConfig>();
            _nav = new MockNavigationAdapter();
            _watcher.Initialize(1, EntityType.Watcher);
            _watcher.Setup(_config, _nav);
        }

        [TearDown]
        public void TearDown()
        {
            if (_go != null)
                Object.DestroyImmediate(_go);
            if (_config != null)
                Object.DestroyImmediate(_config);
        }

        // ----------------------------------------------------------------
        // Target Selection
        // ----------------------------------------------------------------

        [Test]
        public void SelectBestTarget_ChoosesClosest()
        {
            _go.transform.position = Vector3.zero;

            var far = new GameObject("Far");
            far.transform.position = new Vector3(0, 0, 20);

            var close = new GameObject("Close");
            close.transform.position = new Vector3(0, 0, 5);

            var players = new List<Transform> { far.transform, close.transform };
            _watcher.SelectBestTarget(players);

            Assert.AreEqual(close.transform, _watcher.CurrentTarget);

            Object.DestroyImmediate(far);
            Object.DestroyImmediate(close);
        }

        [Test]
        public void SelectBestTarget_SkipsNull()
        {
            _go.transform.position = Vector3.zero;

            var player = new GameObject("Player");
            player.transform.position = new Vector3(0, 0, 10);

            var players = new List<Transform> { null, player.transform, null };
            _watcher.SelectBestTarget(players);

            Assert.AreEqual(player.transform, _watcher.CurrentTarget);

            Object.DestroyImmediate(player);
        }

        // ----------------------------------------------------------------
        // Attack Check
        // ----------------------------------------------------------------

        [Test]
        public void CanAttack_InRange_ReturnsTrue()
        {
            var target = new GameObject("Target");
            target.transform.position = new Vector3(0, 0, 1.0f);
            _go.transform.position = Vector3.zero;
            _watcher.SetTarget(target.transform);

            // Must be in Hunting state
            _watcher.ChangeState(new HuntingState());

            Assert.IsTrue(_watcher.CanAttack());

            Object.DestroyImmediate(target);
        }

        [Test]
        public void CanAttack_OutOfRange_ReturnsFalse()
        {
            var target = new GameObject("Target");
            target.transform.position = new Vector3(0, 0, 5f);
            _go.transform.position = Vector3.zero;
            _watcher.SetTarget(target.transform);

            _watcher.ChangeState(new HuntingState());

            Assert.IsFalse(_watcher.CanAttack());

            Object.DestroyImmediate(target);
        }

        [Test]
        public void CanAttack_NotHunting_ReturnsFalse()
        {
            var target = new GameObject("Target");
            target.transform.position = new Vector3(0, 0, 1.0f);
            _go.transform.position = Vector3.zero;
            _watcher.SetTarget(target.transform);

            // In Frozen state, not Hunting
            _watcher.ChangeState(new FrozenState());

            Assert.IsFalse(_watcher.CanAttack());

            Object.DestroyImmediate(target);
        }

        [Test]
        public void CanAttack_NoTarget_ReturnsFalse()
        {
            _watcher.ChangeState(new HuntingState());
            Assert.IsFalse(_watcher.CanAttack());
        }

        // ----------------------------------------------------------------
        // Spawn Point Selection
        // ----------------------------------------------------------------

        [Test]
        public void SelectSpawnPoint_FiltersTooClose()
        {
            var spawn1 = new GameObject("Spawn1");
            spawn1.transform.position = new Vector3(0, 0, 5); // 5m from player

            var spawn2 = new GameObject("Spawn2");
            spawn2.transform.position = new Vector3(0, 0, 20); // 20m from player

            var player = new GameObject("Player");
            player.transform.position = Vector3.zero;

            var spawns = new List<Transform> { spawn1.transform, spawn2.transform };
            var players = new List<Transform> { player.transform };

            // minDistance = 10m
            var result = WatcherAI.SelectSpawnPoint(spawns, players, 10f);

            Assert.AreEqual(spawn2.transform, result,
                "Should select spawn2 (20m away) since spawn1 is too close (5m)");

            Object.DestroyImmediate(spawn1);
            Object.DestroyImmediate(spawn2);
            Object.DestroyImmediate(player);
        }

        [Test]
        public void SelectSpawnPoint_FiltersVisible()
        {
            var spawn1 = new GameObject("Spawn1");
            spawn1.transform.position = new Vector3(0, 0, 15); // 15m, visible

            var spawn2 = new GameObject("Spawn2");
            spawn2.transform.position = new Vector3(0, 0, 20); // 20m, blocked

            var player = new GameObject("Player");
            player.transform.position = Vector3.zero;

            var spawns = new List<Transform> { spawn1.transform, spawn2.transform };
            var players = new List<Transform> { player.transform };

            // Raycast: spawn1 is visible (not blocked), spawn2 is blocked
            RaycastProvider provider = (origin, target) =>
                target == spawn1.transform.position; // spawn1 = visible, spawn2 = not visible

            var result = WatcherAI.SelectSpawnPoint(spawns, players, 10f, provider);

            Assert.AreEqual(spawn2.transform, result,
                "Should select spawn2 (not visible to player)");

            Object.DestroyImmediate(spawn1);
            Object.DestroyImmediate(spawn2);
            Object.DestroyImmediate(player);
        }

        [Test]
        public void SelectSpawnPoint_FallbackToFarthest()
        {
            var spawn1 = new GameObject("Spawn1");
            spawn1.transform.position = new Vector3(0, 0, 5);

            var spawn2 = new GameObject("Spawn2");
            spawn2.transform.position = new Vector3(0, 0, 8);

            var player = new GameObject("Player");
            player.transform.position = Vector3.zero;

            var spawns = new List<Transform> { spawn1.transform, spawn2.transform };
            var players = new List<Transform> { player.transform };

            // Both too close (minDistance = 20), fallback to farthest
            var result = WatcherAI.SelectSpawnPoint(spawns, players, 20f);

            Assert.AreEqual(spawn2.transform, result,
                "Should fallback to farthest spawn point");

            Object.DestroyImmediate(spawn1);
            Object.DestroyImmediate(spawn2);
            Object.DestroyImmediate(player);
        }

        // ----------------------------------------------------------------
        // Anomaly Intensity
        // ----------------------------------------------------------------

        [Test]
        public void SetAnomalyIntensity_SetsSpeed()
        {
            _watcher.SetAnomalyIntensity(0f);
            Assert.AreEqual(2.5f, _nav.Speed, 0.001f);

            _watcher.SetAnomalyIntensity(1f);
            Assert.AreEqual(3.75f, _nav.Speed, 0.001f);
        }

        // ----------------------------------------------------------------
        // Watcher Type
        // ----------------------------------------------------------------

        [Test]
        public void WatcherAI_IsWatcherType()
        {
            Assert.AreEqual(EntityType.Watcher, _watcher.EntityType);
        }

        // ----------------------------------------------------------------
        // Activate / Deactivate
        // ----------------------------------------------------------------

        [Test]
        public void Activate_TransitionsToSpawning()
        {
            _watcher.Activate();
            Assert.AreEqual(EntityState.Spawning, _watcher.CurrentStateId);
        }
    }
}
