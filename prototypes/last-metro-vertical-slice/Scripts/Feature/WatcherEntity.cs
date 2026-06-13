// VERTICAL SLICE - NOT FOR PRODUCTION
// Date: 2026-06-12
// Source: entity-system GDD, ADR-0007

using UnityEngine;
using UnityEngine.AI;
using LastMetro.Foundation;
using LastMetro.Events;

namespace LastMetro.Feature
{
    /// <summary>
    /// Watcher entity: patrols, detects player gaze, chases if looked at.
    /// Simplified for VS — no network sync, single-player only.
    /// Production uses IPunObservable + Host authority (ADR-0007).
    /// </summary>
    public class WatcherEntity : MonoBehaviour
    {
        [Header("Config")]
        [SerializeField] private float _patrolSpeed = 2f;
        [SerializeField] private float _chaseSpeed = 4.5f;
        [SerializeField] private float _detectionRange = 15f;
        [SerializeField] private float _gazeHoldTime = 1.5f;  // seconds player must look before chase
        [SerializeField] private float _loseTargetTime = 5f;
        [SerializeField] private float _attackRange = 2f;
        [SerializeField] private float _attackDamage = 25f;

        [Header("Patrol")]
        [SerializeField] private Transform[] _patrolPoints;

        private NavMeshAgent _agent;
        private EntityState _state = EntityState.Idle;
        private Transform _targetPlayer;
        private float _gazeTimer;
        private float _loseTimer;
        private int _currentPatrolIndex;

        public EntityState State => _state;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _agent.speed = _patrolSpeed;
        }

        private void Start()
        {
            ChangeState(EntityState.Patrol);
        }

        private void Update()
        {
            switch (_state)
            {
                case EntityState.Patrol: UpdatePatrol(); break;
                case EntityState.Alert: UpdateAlert(); break;
                case EntityState.Chasing: UpdateChase(); break;
            }
        }

        private void UpdatePatrol()
        {
            if (_patrolPoints.Length == 0) return;

            if (!_agent.pathPending && _agent.remainingDistance < 0.5f)
            {
                _currentPatrolIndex = (_currentPatrolIndex + 1) % _patrolPoints.Length;
                _agent.SetDestination(_patrolPoints[_currentPatrolIndex].position);
            }

            // Check for player gaze
            if (CheckPlayerGaze())
                ChangeState(EntityState.Alert);
        }

        private void UpdateAlert()
        {
            // Player is looking — accumulate gaze time
            if (CheckPlayerGaze())
            {
                _gazeTimer += Time.deltaTime;
                if (_gazeTimer >= _gazeHoldTime)
                {
                    ChangeState(EntityState.Chasing);
                    EventBus.Publish(new EntityGazeDetectedEvent(GetInstanceID(), 0));
                }
            }
            else
            {
                // Player looked away — reset
                _gazeTimer = 0;
                ChangeState(EntityState.Patrol);
            }
        }

        private void UpdateChase()
        {
            if (_targetPlayer == null) { ChangeState(EntityState.Patrol); return; }

            _agent.SetDestination(_targetPlayer.position);
            _agent.speed = _chaseSpeed;

            float dist = Vector3.Distance(transform.position, _targetPlayer.position);
            if (dist <= _attackRange)
            {
                // Attack — reduce sanity
                EventBus.Publish(new SanityChangedEvent(
                    0, SanityTier.Disturbed)); // SanitySystem handles the actual drain
            }

            // Lose target if player breaks line of sight
            if (!CheckPlayerGaze())
            {
                _loseTimer += Time.deltaTime;
                if (_loseTimer >= _loseTargetTime)
                {
                    _gazeTimer = 0;
                    _loseTimer = 0;
                    ChangeState(EntityState.Patrol);
                }
            }
            else
            {
                _loseTimer = 0;
            }
        }

        /// <summary>
        /// Three-layer gaze check: distance → FOV → raycast.
        /// Simplified for VS. Production version in GazeDetection class.
        /// </summary>
        private bool CheckPlayerGaze()
        {
            var player = Camera.main;
            if (player == null) return false;

            float dist = Vector3.Distance(transform.position, player.transform.position);
            if (dist > _detectionRange) return false;

            Vector3 dirToEntity = (transform.position - player.transform.position).normalized;
            float angle = Vector3.Angle(player.transform.forward, dirToEntity);
            if (angle > 60f) return false; // 120° FOV

            // Raycast for occlusion
            if (Physics.Raycast(player.transform.position, dirToEntity, out RaycastHit hit, _detectionRange))
            {
                if (hit.transform == transform)
                {
                    _targetPlayer = player.transform;
                    return true;
                }
            }
            return false;
        }

        private void ChangeState(EntityState newState)
        {
            if (_state == newState) return;
            var old = _state;
            _state = newState;

            switch (newState)
            {
                case EntityState.Patrol:
                    _agent.speed = _patrolSpeed;
                    if (_patrolPoints.Length > 0)
                        _agent.SetDestination(_patrolPoints[_currentPatrolIndex].position);
                    break;
                case EntityState.Alert:
                    _agent.ResetPath();
                    break;
                case EntityState.Chasing:
                    _agent.speed = _chaseSpeed;
                    break;
            }

            EventBus.Publish(new EntityStateChangedEvent(GetInstanceID(), old, newState));
        }
    }
}
