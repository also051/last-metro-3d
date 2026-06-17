// ============================================================================
// TerrorDirector.cs — Last Metro Audio
// ============================================================================
// Controls the terror/music intensity system.  Terror level (0-100) is driven
// by multiple sources (anomaly proximity, entity proximity, darkness, low
// sanity, story events).  Thresholds trigger:
//   - Ambient tension layers
//   - BGM transitions (calm → tense → panic)
//   - One-shot stingers
//
// Depends on IAudioAdapter + AmbientManager (both injectable).
// ============================================================================

using System;
using System.Collections.Generic;
using LastMetro.Events.Audio;
using LastMetro.Foundation;

namespace LastMetro.Audio
{
    /// <summary>
    /// Terror level thresholds that trigger audio changes.
    /// </summary>
    public static class TerrorThresholds
    {
        public const float Calm = 0f;       // 0-25: calm ambient
        public const float Uneasy = 25f;     // 25-50: subtle tension
        public const float Tense = 50f;      // 50-75: tension layers + tense BGM
        public const float Panic = 75f;      // 75-100: panic BGM + stingers
    }

    /// <summary>
    /// BGM track mapping per terror tier.
    /// </summary>
    [Serializable]
    public class TerrorBGMConfig
    {
        public string CalmTrackId;
        public string UneasyTrackId;
        public string TenseTrackId;
        public string PanicTrackId;
        public float CrossfadeDuration = 2f;
    }

    /// <summary>
    /// Terror stinger: a one-shot sound triggered at a threshold.
    /// </summary>
    [Serializable]
    public class TerrorStinger
    {
        public string SfxId;
        public float TriggerThreshold;
        public float CooldownSeconds;
        public TerrorSource RequiredSource;
    }

    /// <summary>
    /// Manages terror level and drives audio changes accordingly.
    /// </summary>
    public class TerrorDirector
    {
        private readonly IAudioAdapter _adapter;
        private readonly AmbientManager _ambientManager;

        // Terror state
        private float _terrorLevel;
        private float _maxContribution;
        private readonly Dictionary<TerrorSource, float> _contributions = new Dictionary<TerrorSource, float>();

        // BGM config
        private TerrorBGMConfig _bgmConfig;
        private string _currentBGMTrack;

        // Stingers
        private readonly List<TerrorStinger> _stingers = new List<TerrorStinger>();
        private readonly Dictionary<string, float> _stingerCooldowns = new Dictionary<string, float>();

        // Injectable time source for tests
        private readonly Func<float> _timeSource;
        private float _lastUpdateTime;

        public TerrorDirector(IAudioAdapter adapter, AmbientManager ambientManager,
            Func<float> timeSource = null)
        {
            _adapter = adapter ?? throw new ArgumentNullException(nameof(adapter));
            _ambientManager = ambientManager ?? throw new ArgumentNullException(nameof(ambientManager));
            _timeSource = timeSource ?? (() => UnityEngine.Time.time);
            _lastUpdateTime = _timeSource();
        }

        // ── Properties ───────────────────────────────────────────────

        /// <summary>
        /// Current terror level (0-100).
        /// </summary>
        public float TerrorLevel => _terrorLevel;

        /// <summary>
        /// Current terror tier based on thresholds.
        /// </summary>
        public TerrorTier CurrentTier => _terrorLevel switch
        {
            < TerrorThresholds.Uneasy => TerrorTier.Calm,
            < TerrorThresholds.Tense => TerrorTier.Uneasy,
            < TerrorThresholds.Panic => TerrorTier.Tense,
            _ => TerrorTier.Panic
        };

        /// <summary>
        /// Maximum contribution cap per source.
        /// </summary>
        public float MaxContribution
        {
            get => _maxContribution;
            set => _maxContribution = Math.Max(0f, Math.Min(value, 100f));
        }

        // ── Configuration ────────────────────────────────────────────

        /// <summary>
        /// Set BGM tracks for each terror tier.
        /// </summary>
        public void SetBGMConfig(TerrorBGMConfig config)
        {
            _bgmConfig = config;
        }

        /// <summary>
        /// Add a stinger definition.
        /// </summary>
        public void AddStinger(TerrorStinger stinger)
        {
            _stingers.Add(stinger);
        }

        // ── Terror sources ───────────────────────────────────────────

        /// <summary>
        /// Set contribution from a specific source (0-100).
        /// Values are clamped to MaxContribution.
        /// </summary>
        public void SetContribution(TerrorSource source, float value)
        {
            float clamped = Math.Max(0f, Math.Min(value, _maxContribution > 0f ? _maxContribution : 100f));
            _contributions[source] = clamped;
            RecalculateTerror();
        }

        /// <summary>
        /// Remove a source's contribution entirely.
        /// </summary>
        public void ClearContribution(TerrorSource source)
        {
            _contributions.Remove(source);
            RecalculateTerror();
        }

        /// <summary>
        /// Get contribution from a specific source.
        /// </summary>
        public float GetContribution(TerrorSource source)
        {
            return _contributions.TryGetValue(source, out float val) ? val : 0f;
        }

        // ── Update ───────────────────────────────────────────────────

        /// <summary>
        /// Update terror director (processes stinger cooldowns, etc.).
        /// Should be called each frame / tick.
        /// </summary>
        public void Tick()
        {
            float now = _timeSource();
            float dt = now - _lastUpdateTime;
            _lastUpdateTime = now;

            // Decay stinger cooldowns
            var keys = new List<string>(_stingerCooldowns.Keys);
            foreach (var key in keys)
            {
                _stingerCooldowns[key] -= dt;
                if (_stingerCooldowns[key] <= 0f)
                    _stingerCooldowns.Remove(key);
            }
        }

        // ── Internal ─────────────────────────────────────────────────

        private void RecalculateTerror()
        {
            float oldLevel = _terrorLevel;
            TerrorTier oldTier = CurrentTier;

            // Sum all contributions (capped at 100)
            float sum = 0f;
            foreach (var kvp in _contributions)
                sum += kvp.Value;
            _terrorLevel = Math.Min(sum, 100f);

            TerrorTier newTier = CurrentTier;

            // If tier changed, trigger audio changes
            if (oldTier != newTier)
            {
                UpdateBGMForTier(newTier);
                TryActivateAnomalyOverlay(newTier);

                // Publish event (fire-and-forget — tests won't subscribe)
                EventBus.Publish(new TerrorLevelChangedEvent(oldLevel, _terrorLevel,
                    GetDominantSource()));
            }

            // Check stingers
            CheckStingers();
        }

        private TerrorSource GetDominantSource()
        {
            TerrorSource dominant = TerrorSource.None;
            float maxVal = 0f;
            foreach (var kvp in _contributions)
            {
                if (kvp.Value > maxVal)
                {
                    maxVal = kvp.Value;
                    dominant = kvp.Key;
                }
            }
            return dominant;
        }

        private void UpdateBGMForTier(TerrorTier tier)
        {
            if (_bgmConfig == null) return;

            string trackId = tier switch
            {
                TerrorTier.Calm => _bgmConfig.CalmTrackId,
                TerrorTier.Uneasy => _bgmConfig.UneasyTrackId,
                TerrorTier.Tense => _bgmConfig.TenseTrackId,
                TerrorTier.Panic => _bgmConfig.PanicTrackId,
                _ => _bgmConfig.CalmTrackId
            };

            if (string.IsNullOrEmpty(trackId)) return;
            if (trackId == _currentBGMTrack) return;

            _adapter.PlayBGM(trackId, _bgmConfig.CrossfadeDuration);
            _currentBGMTrack = trackId;
        }

        private void TryActivateAnomalyOverlay(TerrorTier tier)
        {
            if (tier >= TerrorTier.Tense)
                _ambientManager.ActivateAnomalyOverlay(1f);
            else
                _ambientManager.StopAnomalyOverlay(1f);
        }

        private void CheckStingers()
        {
            foreach (var stinger in _stingers)
            {
                if (_terrorLevel < stinger.TriggerThreshold) continue;
                if (_stingerCooldowns.ContainsKey(stinger.SfxId)) continue;
                if (stinger.RequiredSource != TerrorSource.None &&
                    GetContribution(stinger.RequiredSource) <= 0f) continue;

                _adapter.PlaySFX(stinger.SfxId, AudioCategory.SFX);
                _stingerCooldowns[stinger.SfxId] = stinger.CooldownSeconds;
            }
        }

        // ── Reset ────────────────────────────────────────────────────

        /// <summary>
        /// Reset all terror state (e.g., on run end).
        /// </summary>
        public void Reset()
        {
            _terrorLevel = 0f;
            _contributions.Clear();
            _stingerCooldowns.Clear();
            _currentBGMTrack = null;
        }
    }

    /// <summary>
    /// Terror intensity tiers.
    /// </summary>
    public enum TerrorTier
    {
        Calm = 0,
        Uneasy = 1,
        Tense = 2,
        Panic = 3
    }
}
