// VERTICAL SLICE - NOT FOR PRODUCTION
// Date: 2026-06-12
// Source: sanity-system GDD

using UnityEngine;
using LastMetro.Foundation;
using LastMetro.Events;

namespace LastMetro.Feature
{
    /// <summary>
    /// Sanity system: 100→0, affects visual feedback and game over condition.
    /// Tier transitions trigger EventBus events.
    /// </summary>
    public class SanitySystem : MonoBehaviour
    {
        [Header("Config")]
        [SerializeField] private float _maxSanity = 100f;
        [SerializeField] private float _drainRate = 5f;       // per second in danger
        [SerializeField] private float _recoveryRate = 2f;     // per second when safe
        [SerializeField] private float _entityDrainMultiplier = 3f;

        private float _currentSanity;
        private SanityTier _currentTier;
        private bool _inDanger;

        public float CurrentSanity => _currentSanity;
        public float SanityRatio => _currentSanity / _maxSanity;
        public SanityTier CurrentTier => _currentTier;

        private void Awake()
        {
            _currentSanity = _maxSanity;
            _currentTier = SanityTier.Normal;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<EntityGazeDetectedEvent>(OnEntityGaze);
            EventBus.Subscribe<AnomalyDetectedEvent>(OnAnomalyDetected);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EntityGazeDetectedEvent>(OnEntityGaze);
            EventBus.Unsubscribe<AnomalyDetectedEvent>(OnAnomalyDetected);
        }

        private void Update()
        {
            if (_currentSanity <= 0) return;

            float drain = _inDanger ? _drainRate * _entityDrainMultiplier : _drainRate;
            float delta = _inDanger ? -drain : _recoveryRate;
            _currentSanity = Mathf.Clamp(_currentSanity + delta * Time.deltaTime, 0, _maxSanity);

            SanityTier newTier = CalculateTier(_currentSanity);
            if (newTier != _currentTier)
            {
                _currentTier = newTier;
                EventBus.Publish(new SanityChangedEvent(_currentSanity, _currentTier));
            }
        }

        private void OnEntityGaze(EntityGazeDetectedEvent evt)
        {
            _inDanger = true;
            CancelInvoke(nameof(ClearDanger));
            Invoke(nameof(ClearDanger), 2f);
        }

        private void OnAnomalyDetected(AnomalyDetectedEvent evt)
        {
            _currentSanity -= 10f;
            _currentSanity = Mathf.Max(0, _currentSanity);
        }

        private void ClearDanger() => _inDanger = false;

        private SanityTier CalculateTier(float sanity)
        {
            if (sanity > 70) return SanityTier.Normal;
            if (sanity > 40) return SanityTier.Disturbed;
            if (sanity > 20) return SanityTier.Unstable;
            return SanityTier.Collapsed;
        }
    }
}
