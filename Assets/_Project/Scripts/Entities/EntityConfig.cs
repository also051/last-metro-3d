// ============================================================================
// EntityConfig.cs — Last Metro Entities
// ============================================================================
// Entity configuration ScriptableObject. Contains all tuning parameters
// for entity AI behavior. Create via Assets menu: LastMetro > EntityConfig.
//
// GDD: design/gdd/entity-system.md
// ============================================================================

using UnityEngine;

namespace LastMetro.Entities
{
    /// <summary>
    /// Entity AI configuration. All tuning parameters in one place.
    /// </summary>
    [CreateAssetMenu(menuName = "LastMetro/EntityConfig")]
    public class EntityConfig : ScriptableObject
    {
        [Header("Movement")]
        [Tooltip("Base movement speed in m/s")]
        [SerializeField] private float _baseSpeed = 2.5f;

        [Tooltip("Speed multiplier at max anomaly intensity")]
        [SerializeField] private float _intensitySpeedMultiplier = 1.5f;

        [Tooltip("Path update frequency in Hz")]
        [SerializeField] private float _pathUpdateFrequency = 2f;

        [Header("Attack")]
        [Tooltip("Attack range in meters")]
        [SerializeField] private float _attackRange = 1.5f;

        [Tooltip("Attack animation duration in seconds")]
        [SerializeField] private float _attackDuration = 0.5f;

        [Tooltip("Despawn duration after attack in seconds")]
        [SerializeField] private float _despawnDuration = 1.0f;

        [Header("Spawning")]
        [Tooltip("Min distance from players for spawn point selection")]
        [SerializeField] private float _spawnMinDistance = 10f;

        [Tooltip("Minimum spawn delay after anomaly switch (seconds)")]
        [SerializeField] private float _spawnDelayMin = 5f;

        [Tooltip("Maximum spawn delay after anomaly switch (seconds)")]
        [SerializeField] private float _spawnDelayMax = 15f;

        [Tooltip("Minimum respawn cooldown after despawn (seconds)")]
        [SerializeField] private float _respawnCooldownMin = 30f;

        [Tooltip("Maximum respawn cooldown after despawn (seconds)")]
        [SerializeField] private float _respawnCooldownMax = 60f;

        [Tooltip("Maximum concurrent entities of this type per station")]
        [SerializeField] private int _maxConcurrent = 2;

        [Header("Idle")]
        [Tooltip("Minimum idle duration before hunting (seconds)")]
        [SerializeField] private float _idleDurationMin = 3f;

        [Tooltip("Maximum idle duration before hunting (seconds)")]
        [SerializeField] private float _idleDurationMax = 8f;

        [Header("Target Selection")]
        [Tooltip("Target re-evaluation interval in seconds")]
        [SerializeField] private float _targetReevalInterval = 2f;

        [Header("Gaze Detection")]
        [Tooltip("Field of view angle in degrees")]
        [SerializeField] private float _gazeFOV = 60f;

        [Tooltip("Maximum gaze detection distance in meters")]
        [SerializeField] private float _gazeMaxDistance = 30f;

        [Tooltip("FOV reduction multiplier when crouching")]
        [SerializeField] private float _crouchFOVMultiplier = 0.67f;

        // ================================================================
        // Properties
        // ================================================================

        public float BaseSpeed => _baseSpeed;
        public float IntensitySpeedMultiplier => _intensitySpeedMultiplier;
        public float PathUpdateFrequency => _pathUpdateFrequency;
        public float AttackRange => _attackRange;
        public float AttackDuration => _attackDuration;
        public float DespawnDuration => _despawnDuration;
        public float SpawnMinDistance => _spawnMinDistance;
        public float SpawnDelayMin => _spawnDelayMin;
        public float SpawnDelayMax => _spawnDelayMax;
        public float RespawnCooldownMin => _respawnCooldownMin;
        public float RespawnCooldownMax => _respawnCooldownMax;
        public int MaxConcurrent => _maxConcurrent;
        public float IdleDurationMin => _idleDurationMin;
        public float IdleDurationMax => _idleDurationMax;
        public float TargetReevalInterval => _targetReevalInterval;
        public float GazeFOV => _gazeFOV;
        public float GazeMaxDistance => _gazeMaxDistance;
        public float CrouchFOVMultiplier => _crouchFOVMultiplier;

        /// <summary>Get speed scaled by anomaly intensity (0-1).</summary>
        public float GetSpeed(float anomalyIntensity)
        {
            float t = Mathf.Clamp01(anomalyIntensity);
            return _baseSpeed * Mathf.Lerp(1f, _intensitySpeedMultiplier, t);
        }

        /// <summary>Get FOV for a player (reduced when crouching).</summary>
        public float GetFOV(bool isCrouching)
        {
            return isCrouching ? _gazeFOV * _crouchFOVMultiplier : _gazeFOV;
        }
    }
}
