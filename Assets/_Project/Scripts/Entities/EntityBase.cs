// ============================================================================
// EntityBase.cs — Last Metro Entities
// ============================================================================
// Abstract base class for all entity AI. Implements State Pattern state machine.
// Concrete entities (Watcher, Mimic, Hunter) extend this.
//
// ADR-0007: Entity AI Sync — Host-authoritative.
// ============================================================================

using System;
using UnityEngine;
using LastMetro.Foundation;
using LastMetro.Events;
using LastMetro.Events.Entity;

namespace LastMetro.Entities
{
    /// <summary>
    /// Abstract base class for entity AI. State Pattern state machine.
    /// </summary>
    public abstract class EntityBase : MonoBehaviour
    {
        // ================================================================
        // Identity
        // ================================================================

        [Header("Entity Identity")]
        [SerializeField] protected int _entityId;
        [SerializeField] protected EntityType _entityType;

        public int EntityId => _entityId;
        public EntityType EntityType => _entityType;

        // ================================================================
        // State Machine
        // ================================================================

        private IEntityState _currentState;
        private EntityState _currentStateId;

        public EntityState CurrentStateId => _currentStateId;
        public IEntityState CurrentState => _currentState;

        // ================================================================
        // Target
        // ================================================================

        protected Transform _currentTarget;
        public Transform CurrentTarget => _currentTarget;

        // ================================================================
        // Events
        // ================================================================

        public event Action<EntityState, EntityState> OnStateChanged;

        // ================================================================
        // Initialization
        // ================================================================

        public virtual void Initialize(int entityId, EntityType entityType)
        {
            _entityId = entityId;
            _entityType = entityType;
        }

        // ================================================================
        // State Machine
        // ================================================================

        /// <summary>
        /// Change to a new state. Calls Exit on old, Enter on new.
        /// </summary>
        public void ChangeState(IEntityState newState)
        {
            if (_currentState != null)
            {
                _currentState.Exit(this);
            }

            var oldState = _currentStateId;
            _currentState = newState;
            _currentStateId = newState.StateId;

            _currentState.Enter(this);

            // Publish event
            EventBus.Publish(new EntityStateChangedEvent(
                _entityId, oldState, _currentStateId));

            // Fire C# event
            OnStateChanged?.Invoke(oldState, _currentStateId);
        }

        // ================================================================
        // Unity Lifecycle
        // ================================================================

        protected virtual void Update()
        {
            if (_currentState != null)
            {
                _currentState.Update(this, Time.deltaTime);
            }
        }

        // ================================================================
        // Target Management
        // ================================================================

        public void SetTarget(Transform target)
        {
            _currentTarget = target;
        }

        public float GetDistanceToTarget()
        {
            if (_currentTarget == null) return float.MaxValue;
            return Vector3.Distance(transform.position, _currentTarget.position);
        }

        // ================================================================
        // Abstract Methods
        // ================================================================

        /// <summary>Activate the entity (spawn, start AI).</summary>
        public abstract void Activate();

        /// <summary>Deactivate the entity (despawn, stop AI).</summary>
        public abstract void Deactivate();

        // ================================================================
        // State Query Helpers
        // ================================================================

        public bool IsInState(EntityState state) => _currentStateId == state;
        public bool IsAlive => _currentStateId != EntityState.Despawn && _currentStateId != EntityState.Dormant;
    }
}
