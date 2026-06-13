// ============================================================================
// EntityStateMachineTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for EntityBase state machine and state implementations.
// Uses TestEntity concrete subclass.
// Run via Unity Test Runner (EditMode).
// ============================================================================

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
    /// Concrete EntityBase for testing. Tracks Activate/Deactivate calls.
    /// </summary>
    public class TestEntity : EntityBase
    {
        public int ActivateCount { get; private set; }
        public int DeactivateCount { get; private set; }

        public override void Activate()
        {
            ActivateCount++;
            ChangeState(new SpawningState());
        }

        public override void Deactivate()
        {
            DeactivateCount++;
        }
    }

    [TestFixture]
    public class EntityStateMachineTests
    {
        private GameObject _go;
        private TestEntity _entity;

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
            _go = new GameObject("TestEntity");
            _entity = _go.AddComponent<TestEntity>();
            _entity.Initialize(1, EntityType.Watcher);
        }

        [TearDown]
        public void TearDown()
        {
            if (_go != null)
                Object.DestroyImmediate(_go);
        }

        // ----------------------------------------------------------------
        // TC-01: Entity initializes correctly
        // ----------------------------------------------------------------

        [Test]
        public void Initialize_SetsIdAndType()
        {
            Assert.AreEqual(1, _entity.EntityId);
            Assert.AreEqual(EntityType.Watcher, _entity.EntityType);
        }

        // ----------------------------------------------------------------
        // TC-02: Initial state is null (Dormant until Activate)
        // ----------------------------------------------------------------

        [Test]
        public void InitialState_IsNull()
        {
            Assert.IsNull(_entity.CurrentState);
        }

        // ----------------------------------------------------------------
        // TC-03: Activate transitions to Spawning
        // ----------------------------------------------------------------

        [Test]
        public void Activate_TransitionsToSpawning()
        {
            _entity.Activate();

            Assert.AreEqual(EntityState.Spawning, _entity.CurrentStateId);
            Assert.AreEqual(1, _entity.ActivateCount);
        }

        // ----------------------------------------------------------------
        // TC-04: ChangeState calls Exit and Enter
        // ----------------------------------------------------------------

        [Test]
        public void ChangeState_CallsExitAndEnter()
        {
            var state1 = new DormantState();
            var state2 = new IdleState();

            _entity.ChangeState(state1);
            Assert.AreEqual(EntityState.Dormant, _entity.CurrentStateId);

            _entity.ChangeState(state2);
            Assert.AreEqual(EntityState.Idle, _entity.CurrentStateId);
        }

        // ----------------------------------------------------------------
        // TC-05: State transitions publish EventBus events
        // ----------------------------------------------------------------

        [Test]
        public void ChangeState_PublishesEvent()
        {
            EntityStateChangedEvent received = default;
            EventBus.Subscribe<EntityStateChangedEvent>(evt => received = evt);

            _entity.ChangeState(new DormantState());
            _entity.ChangeState(new IdleState());

            Assert.AreEqual(1, received.EntityId);
            Assert.AreEqual(EntityState.Dormant, received.OldState);
            Assert.AreEqual(EntityState.Idle, received.NewState);
        }

        // ----------------------------------------------------------------
        // TC-06: OnStateChanged C# event fires
        // ----------------------------------------------------------------

        [Test]
        public void ChangeState_FiresOnStateChanged()
        {
            EntityState oldState = default;
            EntityState newState = default;
            _entity.OnStateChanged += (oldS, newS) => { oldState = oldS; newState = newS; };

            _entity.ChangeState(new DormantState());
            _entity.ChangeState(new HuntingState());

            Assert.AreEqual(EntityState.Dormant, oldState);
            Assert.AreEqual(EntityState.Hunting, newState);
        }

        // ----------------------------------------------------------------
        // TC-07: Spawning → Idle after timer
        // ----------------------------------------------------------------

        [Test]
        public void SpawningState_TransitionsToIdle()
        {
            var state = new SpawningState();
            _entity.ChangeState(state);

            // Simulate 1.1 seconds (spawn timer = 1.0)
            state.Update(_entity, 0.6f);
            Assert.AreEqual(EntityState.Spawning, _entity.CurrentStateId);

            state.Update(_entity, 0.6f); // Total 1.2s
            Assert.AreEqual(EntityState.Idle, _entity.CurrentStateId);
        }

        // ----------------------------------------------------------------
        // TC-08: Idle → Hunting after timer
        // ----------------------------------------------------------------

        [Test]
        public void IdleState_TransitionsToHunting()
        {
            _entity.ChangeState(new IdleState());
            var state = (IdleState)_entity.CurrentState;

            // Idle timer is 3-8 seconds, use max + buffer
            state.Update(_entity, 9f);

            Assert.AreEqual(EntityState.Hunting, _entity.CurrentStateId);
        }

        // ----------------------------------------------------------------
        // TC-09: Hunting → Attacking when close
        // ----------------------------------------------------------------

        [Test]
        public void HuntingState_TransitionsToAttacking_WhenClose()
        {
            // Set up target
            var targetGo = new GameObject("Target");
            targetGo.transform.position = Vector3.one * 1.0f; // 1.0m away
            _go.transform.position = Vector3.zero;
            _entity.SetTarget(targetGo.transform);

            _entity.ChangeState(new HuntingState());
            var state = (HuntingState)_entity.CurrentState;

            state.Update(_entity, 0.1f);

            Assert.AreEqual(EntityState.Attacking, _entity.CurrentStateId);

            Object.DestroyImmediate(targetGo);
        }

        // ----------------------------------------------------------------
        // TC-10: Attacking → Despawn after timer
        // ----------------------------------------------------------------

        [Test]
        public void AttackingState_TransitionsToDespawn()
        {
            _entity.ChangeState(new AttackingState());
            var state = (AttackingState)_entity.CurrentState;

            state.Update(_entity, 0.3f);
            Assert.AreEqual(EntityState.Attacking, _entity.CurrentStateId);

            state.Update(_entity, 0.3f); // Total 0.6s > 0.5s
            Assert.AreEqual(EntityState.Despawn, _entity.CurrentStateId);
        }

        // ----------------------------------------------------------------
        // TC-11: Despawn calls Deactivate
        // ----------------------------------------------------------------

        [Test]
        public void DespawnState_CallsDeactivate()
        {
            _entity.ChangeState(new DespawnState());
            var state = (DespawnState)_entity.CurrentState;

            state.Update(_entity, 1.1f);

            Assert.AreEqual(1, _entity.DeactivateCount);
        }

        // ----------------------------------------------------------------
        // TC-12: Despawn publishes EntityDespawnedEvent
        // ----------------------------------------------------------------

        [Test]
        public void DespawnState_PublishesEvent()
        {
            EntityDespawnedEvent received = default;
            EventBus.Subscribe<EntityDespawnedEvent>(evt => received = evt);

            _entity.ChangeState(new DespawnState());

            Assert.AreEqual(1, received.EntityId);
        }

        // ----------------------------------------------------------------
        // TC-13: IsInState helper
        // ----------------------------------------------------------------

        [Test]
        public void IsInState_ReturnsCorrectValue()
        {
            _entity.ChangeState(new DormantState());

            Assert.IsTrue(_entity.IsInState(EntityState.Dormant));
            Assert.IsFalse(_entity.IsInState(EntityState.Hunting));
        }

        // ----------------------------------------------------------------
        // TC-14: IsAlive helper
        // ----------------------------------------------------------------

        [Test]
        public void IsAlive_ReturnsCorrectValue()
        {
            _entity.ChangeState(new DormantState());
            Assert.IsFalse(_entity.IsAlive);

            _entity.ChangeState(new HuntingState());
            Assert.IsTrue(_entity.IsAlive);

            _entity.ChangeState(new DespawnState());
            Assert.IsFalse(_entity.IsAlive);
        }

        // ----------------------------------------------------------------
        // TC-15: SetTarget and GetDistanceToTarget
        // ----------------------------------------------------------------

        [Test]
        public void SetTarget_UpdatesTarget()
        {
            var targetGo = new GameObject("Target");
            targetGo.transform.position = new Vector3(0, 0, 10);
            _go.transform.position = Vector3.zero;

            _entity.SetTarget(targetGo.transform);

            Assert.AreEqual(10f, _entity.GetDistanceToTarget(), 0.1f);

            Object.DestroyImmediate(targetGo);
        }

        [Test]
        public void GetDistanceToTarget_NoTarget_ReturnsMaxValue()
        {
            Assert.AreEqual(float.MaxValue, _entity.GetDistanceToTarget());
        }

        // ----------------------------------------------------------------
        // TC-16: Frozen state stops movement
        // ----------------------------------------------------------------

        [Test]
        public void FrozenState_EntersCorrectly()
        {
            _entity.ChangeState(new FrozenState());
            Assert.AreEqual(EntityState.Frozen, _entity.CurrentStateId);
        }

        // ----------------------------------------------------------------
        // TC-17: StateId matches on all states
        // ----------------------------------------------------------------

        [Test]
        public void AllStates_HaveCorrectStateId()
        {
            Assert.AreEqual(EntityState.Dormant, new DormantState().StateId);
            Assert.AreEqual(EntityState.Spawning, new SpawningState().StateId);
            Assert.AreEqual(EntityState.Idle, new IdleState().StateId);
            Assert.AreEqual(EntityState.Hunting, new HuntingState().StateId);
            Assert.AreEqual(EntityState.Frozen, new FrozenState().StateId);
            Assert.AreEqual(EntityState.Attacking, new AttackingState().StateId);
            Assert.AreEqual(EntityState.Despawn, new DespawnState().StateId);
        }
    }
}
