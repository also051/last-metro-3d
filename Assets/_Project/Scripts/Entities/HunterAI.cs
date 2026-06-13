// ============================================================================
// HunterAI.cs — Last Metro Entities
// ============================================================================
// Hunter entity AI. Attracted to noise sources — players running, using items,
// or making sound draw its attention. Silent players can avoid it.
//
// Core mechanic: "Be quiet."
//
// States: Roaming → Tracking → Agitated → Attacking → Despawn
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
    /// Hunter-specific phases.
    /// </summary>
    public enum HunterPhase
    {
        Roaming,        // 巡逻中 — wandering, listening
        Tracking,       // 追踪中 — moving toward noise source
        Agitated,       // 焦躁中 — noise is loud, heightened awareness
        Attacking       // 攻击中 — close to target, attacking
    }

    /// <summary>
    /// Hunter entity AI. Extends EntityBase.
    /// Attracted to noise sources. Silent players can evade.
    /// </summary>
    public class HunterAI : EntityBase
    {
        // ================================================================
        // Dependencies
        // ================================================================

        private EntityConfig _config;
        private INavigationAdapter _navigation;
        private IHunterAdapter _hunterAdapter;

        // ================================================================
        // State
        // ================================================================

        private HunterPhase _hunterPhase = HunterPhase.Roaming;
        private Vector3 _lastNoisePosition;
        private float _currentNoiseLevel;
        private float _noiseMemoryTimer;
        private float _patrolTimer;
        private float _attackCooldown;
        private float _anomalyIntensity;

        // Config
        private const float NoiseDetectionRange = 20f;
        private const float NoiseTrackThreshold = 0.3f;
        private const float NoiseAgitatedThreshold = 0.7f;
        private const float AttackRange = 2.5f;
        private const float AttackCooldownTime = 2f;
        private const float NoiseMemoryDuration = 5f;
        private const float PatrolInterval = 4f;
        private const float RoamingSpeed = 1.5f;
        private const float TrackingSpeed = 3f;
        private const float AgitatedSpeed = 4.5f;

        // ================================================================
        // Initialization
        // ================================================================

        public void Setup(EntityConfig config, INavigationAdapter navigation,
                          IHunterAdapter hunterAdapter)
        {
            _config = config;
            _navigation = navigation;
            _hunterAdapter = hunterAdapter;
        }

        public override void Activate()
        {
            _hunterPhase = HunterPhase.Roaming;
            ChangeState(new SpawningState());
        }

        public override void Deactivate()
        {
            _navigation?.Stop();
            gameObject.SetActive(false);
        }

        /// <summary>Current hunter-specific phase.</summary>
        public HunterPhase HunterPhase => _hunterPhase;

        /// <summary>Current noise level being tracked.</summary>
        public float CurrentNoiseLevel => _currentNoiseLevel;

        // ================================================================
        // Update
        // ================================================================

        protected override void Update()
        {
            base.Update();

            if (CurrentStateId == EntityState.Hunting || CurrentStateId == EntityState.Frozen)
            {
                UpdateHunterBehavior();
            }
        }

        private void UpdateHunterBehavior()
        {
            // Always listen for noise
            UpdateNoiseDetection();

            switch (_hunterPhase)
            {
                case HunterPhase.Roaming:
                    UpdateRoaming();
                    break;
                case HunterPhase.Tracking:
                    UpdateTracking();
                    break;
                case HunterPhase.Agitated:
                    UpdateAgitated();
                    break;
                case HunterPhase.Attacking:
                    UpdateAttacking();
                    break;
            }
        }

        // ================================================================
        // Noise Detection
        // ================================================================

        private void UpdateNoiseDetection()
        {
            if (_hunterAdapter == null) return;

            var sources = _hunterAdapter.GetNoiseSources(transform.position, NoiseDetectionRange);
            if (sources == null || sources.Count == 0)
            {
                _currentNoiseLevel = Mathf.Max(0, _currentNoiseLevel - Time.deltaTime * 0.5f);
                _noiseMemoryTimer -= Time.deltaTime;
                return;
            }

            // Find loudest source
            var loudest = sources[0]; // already sorted by loudness
            _currentNoiseLevel = loudest.NoiseLevel;
            _lastNoisePosition = loudest.Position;
            _noiseMemoryTimer = NoiseMemoryDuration;

            // Phase transitions based on noise level
            if (_currentNoiseLevel >= NoiseAgitatedThreshold)
            {
                if (_hunterPhase != HunterPhase.Agitated && _hunterPhase != HunterPhase.Attacking)
                {
                    _hunterPhase = HunterPhase.Agitated;
                }
            }
            else if (_currentNoiseLevel >= NoiseTrackThreshold)
            {
                if (_hunterPhase == HunterPhase.Roaming)
                {
                    _hunterPhase = HunterPhase.Tracking;
                }
            }
        }

        // ================================================================
        // Roaming — wandering, listening
        // ================================================================

        private void UpdateRoaming()
        {
            if (_navigation == null) return;

            // Wander to random patrol points
            _patrolTimer -= Time.deltaTime;
            if (_patrolTimer <= 0 || _navigation.HasReachedDestination)
            {
                _patrolTimer = PatrolInterval;

                if (_hunterAdapter != null)
                {
                    Vector3 patrolPoint = _hunterAdapter.GetRandomPatrolPoint(
                        transform.position, 10f);
                    _navigation.SetDestination(patrolPoint);
                }
            }

            SetMovementSpeed(RoamingSpeed);
        }

        // ================================================================
        // Tracking — following noise
        // ================================================================

        private void UpdateTracking()
        {
            if (_navigation == null) return;

            // Move toward last known noise position
            _navigation.SetDestination(_lastNoisePosition);
            SetMovementSpeed(TrackingSpeed);

            // If noise stopped and memory expired, return to roaming
            if (_noiseMemoryTimer <= 0 && _currentNoiseLevel < NoiseTrackThreshold)
            {
                _hunterPhase = HunterPhase.Roaming;
                _patrolTimer = 0; // force new patrol point
            }

            // Check if close to noise source — potential attack
            float distToNoise = Vector3.Distance(transform.position, _lastNoisePosition);
            if (distToNoise < AttackRange)
            {
                TryAttackNearby();
            }
        }

        // ================================================================
        // Agitated — high noise, fast movement
        // ================================================================

        private void UpdateAgitated()
        {
            if (_navigation == null) return;

            _navigation.SetDestination(_lastNoisePosition);
            SetMovementSpeed(AgitatedSpeed);

            // Agitated hunters attack at longer range
            float distToNoise = Vector3.Distance(transform.position, _lastNoisePosition);
            if (distToNoise < AttackRange * 1.5f)
            {
                TryAttackNearby();
            }

            // If noise drops, go back to tracking
            if (_currentNoiseLevel < NoiseAgitatedThreshold)
            {
                _hunterPhase = HunterPhase.Tracking;
            }

            // If noise stops entirely and memory expires
            if (_noiseMemoryTimer <= 0 && _currentNoiseLevel < NoiseTrackThreshold)
            {
                _hunterPhase = HunterPhase.Roaming;
                _patrolTimer = 0;
            }
        }

        // ================================================================
        // Attacking
        // ================================================================

        private void UpdateAttacking()
        {
            _attackCooldown -= Time.deltaTime;

            if (_currentTarget != null && _navigation != null)
            {
                _navigation.SetDestination(_currentTarget.position);
                SetMovementSpeed(AgitatedSpeed);

                float dist = Vector3.Distance(transform.position, _currentTarget.position);
                if (dist < AttackRange && _attackCooldown <= 0)
                {
                    _attackCooldown = AttackCooldownTime;
                    EventBus.Publish(new EntityNearPlayerEvent(EntityId, EntityType.Hunter,
                        dist, true));
                }

                // If target moves away, go back to tracking
                if (dist > AttackRange * 3f)
                {
                    _hunterPhase = HunterPhase.Tracking;
                }
            }
            else
            {
                _hunterPhase = HunterPhase.Tracking;
            }
        }

        // ================================================================
        // Helpers
        // ================================================================

        private void TryAttackNearby()
        {
            if (_hunterAdapter == null) return;

            int nearestPlayer = _hunterAdapter.GetNearestPlayer(transform.position, AttackRange);
            if (nearestPlayer >= 0)
            {
                _hunterPhase = HunterPhase.Attacking;
                _attackCooldown = 0;

                // Set target to the player
                Vector3 playerPos = _hunterAdapter.GetPlayerPosition(nearestPlayer);
                if (_navigation != null)
                    _navigation.SetDestination(playerPos);

                EventBus.Publish(new EntityNearPlayerEvent(EntityId, EntityType.Hunter,
                    Vector3.Distance(transform.position, playerPos), true));
            }
        }

        private void SetMovementSpeed(float speed)
        {
            if (_navigation != null)
            {
                // Navigation adapter exposes Speed property
                // We set destination and let the adapter handle speed
                // For now, this is a conceptual speed setting
            }
        }
    }
}
