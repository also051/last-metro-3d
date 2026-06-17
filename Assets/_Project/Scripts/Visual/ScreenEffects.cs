// ============================================================================
// ScreenEffects.cs — Last Metro Visual
// ============================================================================
// Manages screen-wide effects: flash, fade, shake, and color overlay.
// These are transient effects that don't persist in the PostProcessManager.
// ============================================================================

using System;

namespace LastMetro.Visual
{
    /// <summary>
    /// Screen effect types.
    /// </summary>
    public enum ScreenEffectType
    {
        None,
        Flash,
        Fade,
        Shake,
        ColorOverlay
    }

    /// <summary>
    /// Active screen effect state.
    /// </summary>
    public struct ScreenEffectState
    {
        public ScreenEffectType Type;
        public float Intensity;
        public float Duration;
        public float Elapsed;
        public bool IsActive;

        public float Progress => Duration > 0f ? Math.Min(Elapsed / Duration, 1f) : 1f;
        public float Remaining => Math.Max(0f, Duration - Elapsed);
    }

    /// <summary>
    /// Manages screen-wide transient effects.
    /// </summary>
    public class ScreenEffects
    {
        private ScreenEffectState _currentEffect;
        private readonly Func<float> _timeSource;

        public ScreenEffectState CurrentEffect => _currentEffect;
        public bool HasActiveEffect => _currentEffect.IsActive;

        public ScreenEffects(Func<float> timeSource = null)
        {
            _timeSource = timeSource ?? (() => UnityEngine.Time.time);
        }

        /// <summary>
        /// Trigger a screen flash (e.g., anomaly detection).
        /// </summary>
        public void Flash(float intensity = 1f, float duration = 0.3f)
        {
            StartEffect(ScreenEffectType.Flash, intensity, duration);
        }

        /// <summary>
        /// Trigger a screen fade (e.g., floor transition).
        /// </summary>
        public void Fade(float intensity = 1f, float duration = 1f)
        {
            StartEffect(ScreenEffectType.Fade, intensity, duration);
        }

        /// <summary>
        /// Trigger screen shake (e.g., entity attack).
        /// </summary>
        public void Shake(float intensity = 1f, float duration = 0.5f)
        {
            StartEffect(ScreenEffectType.Shake, intensity, duration);
        }

        /// <summary>
        /// Trigger color overlay (e.g., sanity loss).
        /// </summary>
        public void ColorOverlay(float intensity = 1f, float duration = 2f)
        {
            StartEffect(ScreenEffectType.ColorOverlay, intensity, duration);
        }

        /// <summary>
        /// Update active effect. Call each frame/tick.
        /// </summary>
        public void Update(float deltaTime)
        {
            if (!_currentEffect.IsActive) return;

            _currentEffect.Elapsed += deltaTime;
            if (_currentEffect.Elapsed >= _currentEffect.Duration)
            {
                _currentEffect.IsActive = false;
                _currentEffect.Type = ScreenEffectType.None;
            }
        }

        /// <summary>
        /// Cancel any active effect.
        /// </summary>
        public void Cancel()
        {
            _currentEffect.IsActive = false;
            _currentEffect.Type = ScreenEffectType.None;
        }

        /// <summary>
        /// Get current effect intensity (fades over time).
        /// </summary>
        public float GetCurrentIntensity()
        {
            if (!_currentEffect.IsActive) return 0f;
            float progress = _currentEffect.Progress;
            // Fade out linearly
            return _currentEffect.Intensity * (1f - progress);
        }

        private void StartEffect(ScreenEffectType type, float intensity, float duration)
        {
            _currentEffect = new ScreenEffectState
            {
                Type = type,
                Intensity = Math.Max(0f, Math.Min(1f, intensity)),
                Duration = Math.Max(0.01f, duration),
                Elapsed = 0f,
                IsActive = true
            };
        }
    }
}
