// ============================================================================
// AccessibilitySettings — 无障碍设置管理器
// 统一管理所有无障碍配置
// ============================================================================

using System;
using LastMetro.Foundation;

namespace LastMetro.UI
{
    /// <summary>文本大小级别</summary>
    public enum TextSizeLevel
    {
        Small = 0,
        Medium = 1,
        Large = 2,
        ExtraLarge = 3
    }

    /// <summary>屏幕震动强度</summary>
    public enum ScreenShakeLevel
    {
        Off = 0,
        Reduced = 1,
        Normal = 2
    }

    /// <summary>无障碍配置数据</summary>
    public struct AccessibilityData
    {
        // 视觉
        public TextSizeLevel TextSize;
        public ColorblindType ColorblindMode;
        public float ColorblindIntensity;
        public float HUDScale;
        public bool HighContrastUI;

        // 字幕
        public bool SubtitlesEnabled;
        public float SubtitleFontSize;
        public bool SubtitleShowSpeaker;
        public bool SubtitleBackground;

        // 音频
        public bool VisualSoundIndicators;
        public float MasterVolumeBoost;

        // 操作
        public ScreenShakeLevel ScreenShake;
        public bool HoldToSprint;
        public bool ToggleCrouch;
        public float StickDeadzone;
        public bool AutoAimAssist;

        public static AccessibilityData Default => new AccessibilityData
        {
            TextSize = TextSizeLevel.Medium,
            ColorblindMode = ColorblindType.None,
            ColorblindIntensity = 1f,
            HUDScale = 1f,
            HighContrastUI = false,
            SubtitlesEnabled = true,
            SubtitleFontSize = 24f,
            SubtitleShowSpeaker = true,
            SubtitleBackground = true,
            VisualSoundIndicators = false,
            MasterVolumeBoost = 0f,
            ScreenShake = ScreenShakeLevel.Normal,
            HoldToSprint = false,
            ToggleCrouch = false,
            StickDeadzone = 0.15f,
            AutoAimAssist = false
        };
    }

    /// <summary>无障碍设置管理器</summary>
    public sealed class AccessibilitySettings
    {
        private AccessibilityData _data = AccessibilityData.Default;
        private bool _dirty;

        public event Action<AccessibilityData> OnSettingsChanged;
        public event Action<TextSizeLevel> OnTextSizeChanged;
        public event Action<ColorblindType> OnColorblindChanged;
        public event Action<bool> OnSubtitlesToggled;

        public AccessibilityData Data => _data;
        public bool IsDirty => _dirty;

        // ---- 视觉 ----

        public TextSizeLevel TextSize
        {
            get => _data.TextSize;
            set
            {
                if (_data.TextSize == value) return;
                _data.TextSize = value;
                _dirty = true;
                OnTextSizeChanged?.Invoke(value);
                OnSettingsChanged?.Invoke(_data);
            }
        }

        public ColorblindType ColorblindMode
        {
            get => _data.ColorblindMode;
            set
            {
                if (_data.ColorblindMode == value) return;
                _data.ColorblindMode = value;
                _dirty = true;
                OnColorblindChanged?.Invoke(value);
                OnSettingsChanged?.Invoke(_data);
            }
        }

        public float ColorblindIntensity
        {
            get => _data.ColorblindIntensity;
            set
            {
                float clamped = Math.Max(0f, Math.Min(1f, value));
                if (_data.ColorblindIntensity == clamped) return;
                _data.ColorblindIntensity = clamped;
                _dirty = true;
                OnSettingsChanged?.Invoke(_data);
            }
        }

        public float HUDScale
        {
            get => _data.HUDScale;
            set
            {
                float clamped = Math.Max(0.5f, Math.Min(2f, value));
                if (_data.HUDScale == clamped) return;
                _data.HUDScale = clamped;
                _dirty = true;
                OnSettingsChanged?.Invoke(_data);
            }
        }

        public bool HighContrastUI
        {
            get => _data.HighContrastUI;
            set
            {
                if (_data.HighContrastUI == value) return;
                _data.HighContrastUI = value;
                _dirty = true;
                OnSettingsChanged?.Invoke(_data);
            }
        }

        // ---- 字幕 ----

        public bool SubtitlesEnabled
        {
            get => _data.SubtitlesEnabled;
            set
            {
                if (_data.SubtitlesEnabled == value) return;
                _data.SubtitlesEnabled = value;
                _dirty = true;
                OnSubtitlesToggled?.Invoke(value);
                OnSettingsChanged?.Invoke(_data);
            }
        }

        public float SubtitleFontSize
        {
            get => _data.SubtitleFontSize;
            set
            {
                float clamped = Math.Max(12f, Math.Min(48f, value));
                if (_data.SubtitleFontSize == clamped) return;
                _data.SubtitleFontSize = clamped;
                _dirty = true;
                OnSettingsChanged?.Invoke(_data);
            }
        }

        // ---- 音频 ----

        public bool VisualSoundIndicators
        {
            get => _data.VisualSoundIndicators;
            set
            {
                if (_data.VisualSoundIndicators == value) return;
                _data.VisualSoundIndicators = value;
                _dirty = true;
                OnSettingsChanged?.Invoke(_data);
            }
        }

        public float MasterVolumeBoost
        {
            get => _data.MasterVolumeBoost;
            set
            {
                float clamped = Math.Max(0f, Math.Min(1f, value));
                if (_data.MasterVolumeBoost == clamped) return;
                _data.MasterVolumeBoost = clamped;
                _dirty = true;
                OnSettingsChanged?.Invoke(_data);
            }
        }

        // ---- 操作 ----

        public ScreenShakeLevel ScreenShake
        {
            get => _data.ScreenShake;
            set
            {
                if (_data.ScreenShake == value) return;
                _data.ScreenShake = value;
                _dirty = true;
                OnSettingsChanged?.Invoke(_data);
            }
        }

        public bool HoldToSprint
        {
            get => _data.HoldToSprint;
            set
            {
                if (_data.HoldToSprint == value) return;
                _data.HoldToSprint = value;
                _dirty = true;
                OnSettingsChanged?.Invoke(_data);
            }
        }

        public bool ToggleCrouch
        {
            get => _data.ToggleCrouch;
            set
            {
                if (_data.ToggleCrouch == value) return;
                _data.ToggleCrouch = value;
                _dirty = true;
                OnSettingsChanged?.Invoke(_data);
            }
        }

        public float StickDeadzone
        {
            get => _data.StickDeadzone;
            set
            {
                float clamped = Math.Max(0f, Math.Min(0.5f, value));
                if (_data.StickDeadzone == clamped) return;
                _data.StickDeadzone = clamped;
                _dirty = true;
                OnSettingsChanged?.Invoke(_data);
            }
        }

        // ---- 批量操作 ----

        /// <summary>应用完整配置</summary>
        public void Apply(AccessibilityData data)
        {
            _data = data;
            _dirty = true;
            OnSettingsChanged?.Invoke(_data);
        }

        /// <summary>标记为已保存</summary>
        public void ClearDirty()
        {
            _dirty = false;
        }

        /// <summary>重置为默认值</summary>
        public void ResetToDefaults()
        {
            _data = AccessibilityData.Default;
            _dirty = true;
            OnSettingsChanged?.Invoke(_data);
        }

        /// <summary>获取文本缩放倍率</summary>
        public float GetTextScaleMultiplier()
        {
            return _data.TextSize switch
            {
                TextSizeLevel.Small => 0.85f,
                TextSizeLevel.Medium => 1f,
                TextSizeLevel.Large => 1.25f,
                TextSizeLevel.ExtraLarge => 1.5f,
                _ => 1f
            };
        }

        /// <summary>是否启用屏幕震动</summary>
        public bool IsScreenShakeEnabled => _data.ScreenShake != ScreenShakeLevel.Off;

        /// <summary>屏幕震动强度倍率</summary>
        public float ScreenShakeMultiplier => _data.ScreenShake switch
        {
            ScreenShakeLevel.Off => 0f,
            ScreenShakeLevel.Reduced => 0.5f,
            ScreenShakeLevel.Normal => 1f,
            _ => 1f
        };
    }
}
