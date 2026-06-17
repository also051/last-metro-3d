// ============================================================================
// AudioMixerManager.cs — Last Metro Audio
// ============================================================================
// Manages audio mixer volume groups with fade transitions and settings
// persistence.  Wraps IAudioAdapter to provide smooth volume transitions
// and save/load integration.
//
// Volume groups: Master, BGM, SFX, Ambient, Voice, UI.
// Each group can independently fade over a duration.
// ============================================================================

using System;
using System.Collections.Generic;

namespace LastMetro.Audio
{
    /// <summary>
    /// Pending volume fade transition.
    /// </summary>
    internal struct VolumeFade
    {
        public AudioCategory Category;
        public float StartVolume;
        public float TargetVolume;
        public float Duration;
        public float Elapsed;
        public bool IsMaster; // Special: fading master volume
    }

    /// <summary>
    /// Manages audio mixer volume with smooth fade transitions.
    /// Provides a settings persistence interface for save/load.
    /// </summary>
    public class AudioMixerManager
    {
        private readonly IAudioAdapter _adapter;
        private AudioVolumeSettings _settings;
        private readonly List<VolumeFade> _activeFades = new List<VolumeFade>();

        // Injectable time source for tests
        private readonly Func<float> _timeSource;
        private float _lastTickTime;

        // Settings persistence callback
        private Action<AudioVolumeSettings> _saveCallback;
        private Func<AudioVolumeSettings> _loadCallback;

        public AudioMixerManager(IAudioAdapter adapter, Func<float> timeSource = null)
        {
            _adapter = adapter ?? throw new ArgumentNullException(nameof(adapter));
            _timeSource = timeSource ?? (() => UnityEngine.Time.time);
            _lastTickTime = _timeSource();
            _settings = AudioVolumeSettings.Default;
        }

        // ── Properties ───────────────────────────────────────────────

        /// <summary>
        /// Current volume settings.
        /// </summary>
        public AudioVolumeSettings Settings => _settings;

        /// <summary>
        /// Check if any fades are in progress.
        /// </summary>
        public bool IsFading => _activeFades.Count > 0;

        // ── Immediate volume control ─────────────────────────────────

        /// <summary>
        /// Set master volume immediately (0-1).
        /// </summary>
        public void SetMasterVolume(float volume)
        {
            _settings.Master = Math.Max(0f, Math.Min(1f, volume));
            _adapter.SetMasterVolume(_settings.Master);
        }

        /// <summary>
        /// Set category volume immediately (0-1).
        /// </summary>
        public void SetCategoryVolume(AudioCategory category, float volume)
        {
            float clamped = Math.Max(0f, Math.Min(1f, volume));
            SetCategoryValue(category, clamped);
            _adapter.SetCategoryVolume(category, clamped);
        }

        // ── Fade transitions ─────────────────────────────────────────

        /// <summary>
        /// Fade master volume to target over duration.
        /// </summary>
        public void FadeMaster(float targetVolume, float duration)
        {
            targetVolume = Math.Max(0f, Math.Min(1f, targetVolume));
            if (duration <= 0f)
            {
                SetMasterVolume(targetVolume);
                return;
            }

            // Replace existing master fade
            _activeFades.RemoveAll(f => f.IsMaster);
            _activeFades.Add(new VolumeFade
            {
                IsMaster = true,
                StartVolume = _settings.Master,
                TargetVolume = targetVolume,
                Duration = duration,
                Elapsed = 0f
            });
        }

        /// <summary>
        /// Fade category volume to target over duration.
        /// </summary>
        public void FadeCategory(AudioCategory category, float targetVolume, float duration)
        {
            targetVolume = Math.Max(0f, Math.Min(1f, targetVolume));
            if (duration <= 0f)
            {
                SetCategoryVolume(category, targetVolume);
                return;
            }

            float current = GetCategoryValue(category);

            // Replace existing fade for this category
            _activeFades.RemoveAll(f => !f.IsMaster && f.Category == category);
            _activeFades.Add(new VolumeFade
            {
                Category = category,
                IsMaster = false,
                StartVolume = current,
                TargetVolume = targetVolume,
                Duration = duration,
                Elapsed = 0f
            });
        }

        // ── Settings persistence ─────────────────────────────────────

        /// <summary>
        /// Register persistence callbacks for save/load.
        /// </summary>
        public void RegisterPersistence(Action<AudioVolumeSettings> save, Func<AudioVolumeSettings> load)
        {
            _saveCallback = save;
            _loadCallback = load;
        }

        /// <summary>
        /// Save current settings via registered callback.
        /// </summary>
        public void SaveSettings()
        {
            _saveCallback?.Invoke(_settings);
        }

        /// <summary>
        /// Load settings via registered callback and apply.
        /// </summary>
        public void LoadSettings()
        {
            if (_loadCallback == null) return;

            var loaded = _loadCallback();
            _settings = loaded;
            _adapter.ApplyVolumeSettings(_settings);
        }

        /// <summary>
        /// Apply settings and save.
        /// </summary>
        public void ApplyAndSave(AudioVolumeSettings settings)
        {
            _settings = settings;
            _adapter.ApplyVolumeSettings(_settings);
            SaveSettings();
        }

        /// <summary>
        /// Reset to default settings.
        /// </summary>
        public void ResetToDefaults()
        {
            _settings = AudioVolumeSettings.Default;
            _adapter.ApplyVolumeSettings(_settings);
            _activeFades.Clear();
        }

        // ── Tick ─────────────────────────────────────────────────────

        /// <summary>
        /// Process active volume fades. Call each frame/tick.
        /// </summary>
        public void Tick()
        {
            if (_activeFades.Count == 0) return;

            float now = _timeSource();
            float dt = now - _lastTickTime;
            _lastTickTime = now;

            for (int i = _activeFades.Count - 1; i >= 0; i--)
            {
                var fade = _activeFades[i];
                fade.Elapsed += dt;

                float t = Math.Min(fade.Elapsed / fade.Duration, 1f);
                float currentVolume = fade.StartVolume + (fade.TargetVolume - fade.StartVolume) * t;

                if (fade.IsMaster)
                {
                    _settings.Master = currentVolume;
                    _adapter.SetMasterVolume(currentVolume);
                }
                else
                {
                    SetCategoryValue(fade.Category, currentVolume);
                    _adapter.SetCategoryVolume(fade.Category, currentVolume);
                }

                if (t >= 1f)
                    _activeFades.RemoveAt(i);
                else
                    _activeFades[i] = fade;
            }
        }

        // ── Internal helpers ─────────────────────────────────────────

        private float GetCategoryValue(AudioCategory category) => category switch
        {
            AudioCategory.BGM => _settings.BGM,
            AudioCategory.SFX => _settings.SFX,
            AudioCategory.Ambient => _settings.Ambient,
            AudioCategory.Voice => _settings.Voice,
            AudioCategory.UI => _settings.UI,
            _ => 1f
        };

        private void SetCategoryValue(AudioCategory category, float value)
        {
            switch (category)
            {
                case AudioCategory.BGM: _settings.BGM = value; break;
                case AudioCategory.SFX: _settings.SFX = value; break;
                case AudioCategory.Ambient: _settings.Ambient = value; break;
                case AudioCategory.Voice: _settings.Voice = value; break;
                case AudioCategory.UI: _settings.UI = value; break;
            }
        }
    }
}
