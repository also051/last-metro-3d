// ============================================================================
// WatcherAI.cs — Last Metro Entities
// ============================================================================
// Watcher entity AI. Stops when looked at, moves toward nearest player
// when unwatched. Instant kill at 1.5m range.
//
// Core mechanic: "Don't blink."
//
// GDD: design/gdd/entity-system.md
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
    /// Watcher entity AI. Extends EntityBase.
    /// Uses GazeDetection for freeze mechanic.
    /// </summary>
    public class WatcherAI : EntityBase
    {
        // ================================================================
        // Dependencies
        // ================================================================

        private EntityConfig _config;
        private INavigationAdapter _navigation;
        private RaycastProvider _raycastProvider;

        // ================================================================
        // State
        // ================================================================

        private float _targetReevalTimer;
        private float _pathUpdateTimer;
        private bool _isBeingWatched;
        private float _anomalyIntensity;

        // ================================================================
        // Initialization
        // ================================================================

        public void Setup(EntityConfig config, INavigationAdapter navigation,
                          RaycastProvider raycastProvider = null)
        {
            _config = config;
            _navigation = navigation;
            _raycastProvider = raycastProvider;
        }

        public override void Activate()
        {
            ChangeState(new SpawningState());
        }

        public override void Deactivate()
        {
            _navigation?.Stop();
            gameObject.SetActive(false);
        }

        // ================================================================
        // Watcher-Specific Update
        // ================================================================

        protected override void Update()
        {
            base.Update();

            if (CurrentStateId == EntityState.Hunting || CurrentStateId == EntityState.Frozen)
            {
                UpdateGazeCheck();
                UpdateTargetReeval();
                UpdatePathfinding();
            }
        }

        // ================================================================
        // Gaze Detection
        // ================================================================

        private void UpdateGazeCheck()
        {
            // Check if any player is looking at this entity
            bool wasWatched = _isBeingWatched;
            _isBeingWatched = false;

            // TODO: Iterate over actual players when integrated
            // For now, check against single target
            if (_currentTarget != null && _config != null)
            {
                float fov = _config.GazeFOV;
                _isBeingWatched = GazeDetection.IsLookingAt(
                    _currentTarget.position,
                    _currentTarget.forward,
                    transform.position,
                    fov,
                    _config.GazeMaxDistance,
                    _raycastProvider);
            }

            // State transitions based on gaze
            if (_isBeingWatched && CurrentStateId == EntityState.Hunting)
            {
                ChangeState(new FrozenState());
            }
            else if (!_isBeingWatched && CurrentStateId == EntityState.Frozen)
            {
                ChangeState(new HuntingState());
            }
        }

        // ================================================================
        // Target Selection
        // ================================================================

        private void UpdateTargetReeval()
        {
            _targetReevalTimer -= Time.deltaTime;
            if (_targetReevalTimer <= 0)
            {
                _targetReevalTimer = _config?.TargetReevalInterval ?? 2f;
                SelectBestTarget();
            }
        }

        /// <summary>
        /// Select the closest non-breakdown player as target.
        /// </summary>
        public void SelectBestTarget()
        {
            // TODO: Get actual player list from GameManager
            // For now, keep current target
        }

        /// <summary>
        /// Select best target from a list of players.
        /// </summary>
        public void SelectBestTarget(IList<Transform> players)
        {
            float closestDist = float.MaxValue;
            Transform closest = null;

            foreach (var player in players)
            {
                if (player == null) continue;

                float dist = Vector3.Distance(transform.position, player.position);
                if (dist < closestDist)
                {
                    closestDist = dist;
                    closest = player;
                }
            }

            if (closest != null)
            {
                SetTarget(closest);
            }
        }

        // ================================================================
        // Pathfinding
        // ================================================================

        private void UpdatePathfinding()
        {
            if (_navigation == null || _currentTarget == null) return;
            if (CurrentStateId == EntityState.Frozen) return;

            _pathUpdateTimer -= Time.deltaTime;
            if (_pathUpdateTimer <= 0)
            {
                _pathUpdateTimer = 1f / (_config?.PathUpdateFrequency ?? 2f);
                _navigation.SetDestination(_currentTarget.position);
            }
        }

        // ================================================================
        // Attack
        // ================================================================

        /// <summary>
        /// Check if attack conditions are met.
        /// </summary>
        public bool CanAttack()
        {
            if (CurrentStateId != EntityState.Hunting) return false;
            if (_currentTarget == null) return false;
            float distance = GetDistanceToTarget();
            return distance <= (_config?.AttackRange ?? 1.5f);
        }

        /// <summary>
        /// Execute attack on current target.
        /// </summary>
        public void ExecuteAttack()
        {
            if (!CanAttack()) return;

            // Publish kill event
            EventBus.Publish(new EntityPlayerKilledEvent(
                _entityId, _currentTarget.GetInstanceID()));

            // Transition to attacking state
            ChangeState(new AttackingState());
        }

        // ================================================================
        // Spawn Point Selection
        // ================================================================

        /// <summary>
        /// Select a valid spawn point from candidates.
        /// Filters out points too close to or visible to players.
        /// </summary>
        public static Transform SelectSpawnPoint(
            IList<Transform> spawnPoints,
            IList<Transform> players,
            float minDistance,
            RaycastProvider raycastProvider = null)
        {
            var validPoints = new List<Transform>();

            foreach (var point in spawnPoints)
            {
                if (point == null) continue;

                bool tooClose = false;
                bool visible = false;

                foreach (var player in players)
                {
                    if (player == null) continue;

                    float dist = Vector3.Distance(point.position, player.position);
                    if (dist < minDistance)
                    {
                        tooClose = true;
                        break;
                    }

                    // Check if visible to player
                    if (raycastProvider != null)
                    {
                        if (!raycastProvider(player.position, point.position))
                        {
                            visible = true;
                            break;
                        }
                    }
                }

                if (!tooClose && !visible)
                {
                    validPoints.Add(point);
                }
            }

            if (validPoints.Count > 0)
            {
                return validPoints[Random.Range(0, validPoints.Count)];
            }

            // Fallback: use farthest point
            if (spawnPoints.Count > 0)
            {
                Transform farthest = null;
                float maxDist = 0;

                foreach (var point in spawnPoints)
                {
                    if (point == null) continue;
                    float minDistToPlayer = float.MaxValue;
                    foreach (var player in players)
                    {
                        if (player == null) continue;
                        float d = Vector3.Distance(point.position, player.position);
                        if (d < minDistToPlayer) minDistToPlayer = d;
                    }
                    if (minDistToPlayer > maxDist)
                    {
                        maxDist = minDistToPlayer;
                        farthest = point;
                    }
                }
                return farthest;
            }

            return null;
        }

        // ================================================================
        // Anomaly Intensity
        // ================================================================

        public void SetAnomalyIntensity(float intensity)
        {
            _anomalyIntensity = Mathf.Clamp01(intensity);
            if (_navigation != null && _config != null)
            {
                _navigation.Speed = _config.GetSpeed(_anomalyIntensity);
            }
        }
    }
}
