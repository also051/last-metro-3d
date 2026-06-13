// ============================================================================
// MimicAI.cs — Last Metro Entities
// ============================================================================
// Mimic entity AI. Disguises as a teammate, approaches target, reveals and
// attacks when close enough or when player stares at it.
//
// Core mechanic: "Is that really my teammate?"
//
// States: Disguised → Approaching → Revealed → Attacking → Despawn
// ============================================================================

using System.Collections.Generic;
using UnityEngine;
using LastMetro.Entities.States;
using LastMetro.Events;
using LastMetro.Events.Entity;
using LastMetro.Foundation;

namespace LastMetro.Entities
{
    /// <summary>
    /// Mimic-specific states (extends base EntityState).
    /// </summary>
    public enum MimicPhase
    {
        Disguised,      // 伪装中 — looks like a teammate
        Approaching,    // 接近中 — moving toward target
        Revealed,       // 已识破 — true form visible
        Attacking       // 攻击中 — lunging at player
    }

    /// <summary>
    /// Mimic entity AI. Extends EntityBase.
    /// Disguises as a teammate until close or detected.
    /// </summary>
    public class MimicAI : EntityBase
    {
        // ================================================================
        // Dependencies
        // ================================================================

        private EntityConfig _config;
        private INavigationAdapter _navigation;
        private IMimicAdapter _mimicAdapter;

        // ================================================================
        // State
        // ================================================================

        private MimicPhase _mimicPhase = MimicPhase.Disguised;
        private int _disguiseAsActorId = -1;
        private float _revealTimer;
        private float _stareTimer;
        private bool _isBeingStaredAt;
        private float _attackCooldown;
        private float _anomalyIntensity;

        // Config
        private const float RevealDistance = 3f;
        private const float StareRevealTime = 2f;
        private const float AttackRange = 2f;
        private const float AttackCooldownTime = 1.5f;
        private const float DisguiseReevalInterval = 3f;
        private float _disguiseReevalTimer;

        // ================================================================
        // Initialization
        // ================================================================

        public void Setup(EntityConfig config, INavigationAdapter navigation,
                          IMimicAdapter mimicAdapter)
        {
            _config = config;
            _navigation = navigation;
            _mimicAdapter = mimicAdapter;
        }

        public override void Activate()
        {
            _mimicPhase = MimicPhase.Disguised;
            ChangeState(new SpawningState());
        }

        public override void Deactivate()
        {
            _navigation?.Stop();
            gameObject.SetActive(false);
        }

        /// <summary>Which player the mimic is disguised as.</summary>
        public int DisguiseAsActorId => _disguiseAsActorId;

        /// <summary>Current mimic-specific phase.</summary>
        public MimicPhase MimicPhase => _mimicPhase;

        // ================================================================
        // Update
        // ================================================================

        protected override void Update()
        {
            base.Update();

            if (CurrentStateId == EntityState.Hunting || CurrentStateId == EntityState.Frozen)
            {
                UpdateMimicBehavior();
            }
        }

        private void UpdateMimicBehavior()
        {
            switch (_mimicPhase)
            {
                case MimicPhase.Disguised:
                    UpdateDisguised();
                    break;
                case MimicPhase.Approaching:
                    UpdateApproaching();
                    break;
                case MimicPhase.Revealed:
                    UpdateRevealed();
                    break;
                case MimicPhase.Attacking:
                    UpdateAttacking();
                    break;
            }
        }

        // ================================================================
        // Disguised — pretend to be a teammate
        // ================================================================

        private void UpdateDisguised()
        {
            // Re-evaluate disguise target
            _disguiseReevalTimer -= Time.deltaTime;
            if (_disguiseReevalTimer <= 0)
            {
                _disguiseReevalTimer = DisguiseReevalInterval;
                SelectDisguiseTarget();
            }

            // Check if any player is staring at us
            UpdateStareDetection();

            // If being stared at from close range, reveal
            if (_isBeingStaredAt)
            {
                float distToTarget = GetDistanceToTarget();
                if (distToTarget < RevealDistance * 2f)
                {
                    _stareTimer += Time.deltaTime;
                    if (_stareTimer >= StareRevealTime)
                    {
                        Reveal();
                        return;
                    }
                }
            }
            else
            {
                _stareTimer = Mathf.Max(0, _stareTimer - Time.deltaTime * 0.5f);
            }

            // Move toward target (casual speed while disguised)
            if (_currentTarget != null && _navigation != null)
            {
                _navigation.SetDestination(_currentTarget.position);

                // Check if close enough to transition to Approaching
                float dist = GetDistanceToTarget();
                if (dist < RevealDistance)
                {
                    _mimicPhase = MimicPhase.Approaching;
                }
            }
        }

        // ================================================================
        // Approaching — closing in on target
        // ================================================================

        private void UpdateApproaching()
        {
            UpdateStareDetection();

            // Stare detection is faster when close
            if (_isBeingStaredAt)
            {
                _stareTimer += Time.deltaTime * 1.5f;
                if (_stareTimer >= StareRevealTime * 0.7f)
                {
                    Reveal();
                    return;
                }
            }
            else
            {
                _stareTimer = Mathf.Max(0, _stareTimer - Time.deltaTime);
            }

            // Move toward target at slightly faster speed
            if (_currentTarget != null && _navigation != null)
            {
                _navigation.SetDestination(_currentTarget.position);

                float dist = GetDistanceToTarget();
                if (dist < AttackRange)
                {
                    Reveal();
                }
            }
        }

        // ================================================================
        // Revealed — true form visible, preparing to attack
        // ================================================================

        private void UpdateRevealed()
        {
            _revealTimer -= Time.deltaTime;
            if (_revealTimer <= 0)
            {
                _mimicPhase = MimicPhase.Attacking;
                EventBus.Publish(new EntityNearPlayerEvent(EntityId, EntityType.Mimic,
                    GetDistanceToTarget(), false));
            }
        }

        // ================================================================
        // Attacking — lunge at player
        // ================================================================

        private void UpdateAttacking()
        {
            _attackCooldown -= Time.deltaTime;

            if (_currentTarget != null && _navigation != null)
            {
                _navigation.SetDestination(_currentTarget.position);

                float dist = GetDistanceToTarget();
                if (dist < AttackRange && _attackCooldown <= 0)
                {
                    // Attack!
                    _attackCooldown = AttackCooldownTime;
                    EventBus.Publish(new EntityNearPlayerEvent(EntityId, EntityType.Mimic,
                        dist, true));
                }
            }
        }

        // ================================================================
        // Helpers
        // ================================================================

        private void Reveal()
        {
            _mimicPhase = MimicPhase.Revealed;
            _revealTimer = 0.5f; // brief pause before attacking
            ChangeState(new HuntingState());

            EventBus.Publish(new EntityStateChangedEvent(EntityId,
                EntityState.Frozen, EntityState.Hunting));
        }

        private void SelectDisguiseTarget()
        {
            if (_mimicAdapter == null) return;

            var teammates = _mimicAdapter.GetTeammates(EntityId);
            if (teammates == null || teammates.Count == 0) return;

            // Pick a random alive teammate
            var alive = teammates.FindAll(t => t.IsAlive);
            if (alive.Count == 0) return;

            var chosen = alive[Random.Range(0, alive.Count)];
            _disguiseAsActorId = chosen.ActorId;
            SetTargetByPosition(chosen.Position);
        }

        private void UpdateStareDetection()
        {
            if (_mimicAdapter == null || _currentTarget == null)
            {
                _isBeingStaredAt = false;
                return;
            }

            // Check if any player is looking at the mimic
            _isBeingStaredAt = false;
            var teammates = _mimicAdapter.GetTeammates(EntityId);
            if (teammates == null) return;

            float checkDist = _config?.GazeMaxDistance ?? 15f;
            foreach (var player in teammates)
            {
                if (!player.IsAlive) continue;
                if (_mimicAdapter.IsPlayerLookingAt(player.ActorId, transform.position, checkDist))
                {
                    _isBeingStaredAt = true;
                    break;
                }
            }
        }

        private float GetDistanceToTarget()
        {
            if (_currentTarget == null) return float.MaxValue;
            if (_mimicAdapter != null)
                return _mimicAdapter.GetDistance(transform.position, _currentTarget.position);
            return Vector3.Distance(transform.position, _currentTarget.position);
        }

        private void SetTargetByPosition(Vector3 position)
        {
            // Create a temporary target or use navigation directly
            if (_navigation != null)
                _navigation.SetDestination(position);
        }
    }
}
