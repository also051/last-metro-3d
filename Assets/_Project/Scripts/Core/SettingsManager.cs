// ============================================================================
// SettingsManager.cs — Last Metro Core
// ============================================================================
// Manages game settings: audio volumes, graphics quality, key bindings,
// and language.  Persists via ISaveAdapter.  Publishes events on change.
//
// Design:
//   - Dirty flag: only serializes when settings changed
//   - Event-driven: publishes SettingsChangedEvent for reactive systems
//   - AudioVolumeSettings integration: bridges settings ↔ audio mixer
// ============================================================================

using System;
using LastMetro.Audio;
using LastMetro.Foundation;

namespace LastMetro.Core
{
    // ── Events ───────────────────────────────────────────────────────

    /// <summary>
    /// Published when any setting changes.
    /// </summary>
    public readonly struct SettingsChangedEvent
    {
        public readonly SettingType SettingType;
        public readonly string Key;

        public SettingsChangedEvent(SettingType type, string key)
        {
            SettingType = type;
            Key = key;
        }
    }

    /// <summary>
    /// Setting categories.
    /// </summary>
    public enum SettingType
    {
        Audio,
        Graphics,
        Controls,
        Language,
        Gameplay
    }

    /// <summary>
    /// Graphics quality levels.
    /// </summary>
    public enum GraphicsQuality
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Ultra = 3
    }

    /// <summary>
    /// Game settings data structure.
    /// </summary>
    [Serializable]
    public class GameSettings
    {
        // Audio
        public float MasterVolume = 1f;
        public float BGMVolume = 0.8f;
        public float SFXVolume = 1f;
        public float AmbientVolume = 0.7f;
        public float VoiceVolume = 1f;
        public float UIVolume = 0.8f;

        // Graphics
        public GraphicsQuality Quality = GraphicsQuality.High;
        public bool VSync = true;
        public int TargetFPS = 60;
        public bool FullScreen = true;

        // Controls
        public float MouseSensitivity = 1f;
        public bool InvertY = false;

        // Language
        public string Language = "zh-CN";

        // Gameplay
        public bool Subtitles = true;
        public float SubtitleSize = 1f;
        public bool ShowDamageNumbers = true;
        public bool AutoSave = true;
    }

    /// <summary>
    /// Manages game settings with persistence.
    /// </summary>
    public class SettingsManager
    {
        private const string SettingsKey = "GameSettings";

        private readonly ISaveAdapter _adapter;
        private GameSettings _settings;
        private bool _isDirty;

        public SettingsManager(ISaveAdapter adapter)
        {
            _adapter = adapter ?? throw new ArgumentNullException(nameof(adapter));
            _settings = new GameSettings();
        }

        // ── Properties ───────────────────────────────────────────────

        /// <summary>
        /// Current settings (read-only copy).
        /// </summary>
        public GameSettings Settings => _settings;

        /// <summary>
        /// Whether settings have been modified since last save.
        /// </summary>
        public bool IsDirty => _isDirty;

        // ── Audio settings ───────────────────────────────────────────

        public void SetMasterVolume(float volume)
        {
            _settings.MasterVolume = Clamp01(volume);
            MarkDirty(SettingType.Audio, nameof(GameSettings.MasterVolume));
        }

        public void SetBGMVolume(float volume)
        {
            _settings.BGMVolume = Clamp01(volume);
            MarkDirty(SettingType.Audio, nameof(GameSettings.BGMVolume));
        }

        public void SetSFXVolume(float volume)
        {
            _settings.SFXVolume = Clamp01(volume);
            MarkDirty(SettingType.Audio, nameof(GameSettings.SFXVolume));
        }

        public void SetAmbientVolume(float volume)
        {
            _settings.AmbientVolume = Clamp01(volume);
            MarkDirty(SettingType.Audio, nameof(GameSettings.AmbientVolume));
        }

        public void SetVoiceVolume(float volume)
        {
            _settings.VoiceVolume = Clamp01(volume);
            MarkDirty(SettingType.Audio, nameof(GameSettings.VoiceVolume));
        }

        public void SetUIVolume(float volume)
        {
            _settings.UIVolume = Clamp01(volume);
            MarkDirty(SettingType.Audio, nameof(GameSettings.UIVolume));
        }

        // ── Graphics settings ────────────────────────────────────────

        public void SetQuality(GraphicsQuality quality)
        {
            _settings.Quality = quality;
            MarkDirty(SettingType.Graphics, nameof(GameSettings.Quality));
        }

        public void SetVSync(bool enabled)
        {
            _settings.VSync = enabled;
            MarkDirty(SettingType.Graphics, nameof(GameSettings.VSync));
        }

        public void SetTargetFPS(int fps)
        {
            _settings.TargetFPS = Math.Max(15, Math.Min(fps, 240));
            MarkDirty(SettingType.Graphics, nameof(GameSettings.TargetFPS));
        }

        public void SetFullScreen(bool fullScreen)
        {
            _settings.FullScreen = fullScreen;
            MarkDirty(SettingType.Graphics, nameof(GameSettings.FullScreen));
        }

        // ── Controls settings ────────────────────────────────────────

        public void SetMouseSensitivity(float sensitivity)
        {
            _settings.MouseSensitivity = Math.Max(0.1f, Math.Min(sensitivity, 5f));
            MarkDirty(SettingType.Controls, nameof(GameSettings.MouseSensitivity));
        }

        public void SetInvertY(bool invert)
        {
            _settings.InvertY = invert;
            MarkDirty(SettingType.Controls, nameof(GameSettings.InvertY));
        }

        // ── Language settings ────────────────────────────────────────

        public void SetLanguage(string language)
        {
            if (string.IsNullOrEmpty(language))
                throw new ArgumentException("Language cannot be empty.");
            _settings.Language = language;
            MarkDirty(SettingType.Language, nameof(GameSettings.Language));
        }

        // ── Gameplay settings ────────────────────────────────────────

        public void SetSubtitles(bool enabled)
        {
            _settings.Subtitles = enabled;
            MarkDirty(SettingType.Gameplay, nameof(GameSettings.Subtitles));
        }

        public void SetSubtitleSize(float size)
        {
            _settings.SubtitleSize = Math.Max(0.5f, Math.Min(size, 2f));
            MarkDirty(SettingType.Gameplay, nameof(GameSettings.SubtitleSize));
        }

        public void SetShowDamageNumbers(bool show)
        {
            _settings.ShowDamageNumbers = show;
            MarkDirty(SettingType.Gameplay, nameof(GameSettings.ShowDamageNumbers));
        }

        public void SetAutoSave(bool enabled)
        {
            _settings.AutoSave = enabled;
            MarkDirty(SettingType.Gameplay, nameof(GameSettings.AutoSave));
        }

        // ── Bulk operations ──────────────────────────────────────────

        /// <summary>
        /// Apply multiple settings at once (e.g., from a settings screen).
        /// </summary>
        public void ApplySettings(GameSettings newSettings)
        {
            if (newSettings == null) throw new ArgumentNullException(nameof(newSettings));
            _settings = newSettings;
            MarkDirty(SettingType.Audio, "ApplyAll");
        }

        /// <summary>
        /// Reset all settings to defaults.
        /// </summary>
        public void ResetToDefaults()
        {
            _settings = new GameSettings();
            MarkDirty(SettingType.Audio, "Reset");
        }

        // ── Audio integration ────────────────────────────────────────

        /// <summary>
        /// Convert current settings to AudioVolumeSettings for the audio system.
        /// </summary>
        public AudioVolumeSettings ToAudioVolumeSettings()
        {
            return new AudioVolumeSettings
            {
                Master = _settings.MasterVolume,
                BGM = _settings.BGMVolume,
                SFX = _settings.SFXVolume,
                Ambient = _settings.AmbientVolume,
                Voice = _settings.VoiceVolume,
                UI = _settings.UIVolume
            };
        }

        /// <summary>
        /// Apply AudioVolumeSettings to settings (e.g., after mixer changes).
        /// </summary>
        public void FromAudioVolumeSettings(AudioVolumeSettings audio)
        {
            _settings.MasterVolume = audio.Master;
            _settings.BGMVolume = audio.BGM;
            _settings.SFXVolume = audio.SFX;
            _settings.AmbientVolume = audio.Ambient;
            _settings.VoiceVolume = audio.Voice;
            _settings.UIVolume = audio.UI;
            MarkDirty(SettingType.Audio, "FromAudio");
        }

        // ── Persistence ──────────────────────────────────────────────

        /// <summary>
        /// Save settings to adapter. No-op if not dirty.
        /// </summary>
        public bool Save()
        {
            if (!_isDirty) return false;

            string json = UnityEngine.JsonUtility.ToJson(_settings);
            _adapter.Save(SettingsKey, json);
            _isDirty = false;
            return true;
        }

        /// <summary>
        /// Load settings from adapter. Falls back to defaults if not found.
        /// </summary>
        public bool Load()
        {
            if (!_adapter.HasKey(SettingsKey)) return false;

            string json = _adapter.Load(SettingsKey);
            if (string.IsNullOrEmpty(json)) return false;

            try
            {
                var loaded = UnityEngine.JsonUtility.FromJson<GameSettings>(json);
                if (loaded != null)
                {
                    _settings = loaded;
                    _isDirty = false;
                    return true;
                }
            }
            catch (Exception)
            {
                // Corrupted settings — fall back to defaults
            }

            return false;
        }

        /// <summary>
        /// Delete saved settings.
        /// </summary>
        public void DeleteSaved()
        {
            _adapter.Delete(SettingsKey);
        }

        // ── Internal ─────────────────────────────────────────────────

        private void MarkDirty(SettingType type, string key)
        {
            _isDirty = true;
            EventBus.Publish(new SettingsChangedEvent(type, key));
        }

        private static float Clamp01(float value)
        {
            return Math.Max(0f, Math.Min(value, 1f));
        }
    }
}
