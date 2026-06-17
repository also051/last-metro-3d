// ============================================================================
// AccessibilityEvents — 无障碍系统事件定义
// ============================================================================

using LastMetro.UI;

namespace LastMetro.UI.Events
{
    public struct SubtitleAddedEvent
    {
        public int SubtitleId;
        public string SpeakerName;
        public string Text;
        public float Duration;
        public SubtitlePriority Priority;
    }

    public struct SubtitleRemovedEvent
    {
        public int SubtitleId;
    }

    public struct ColorblindChangedEvent
    {
        public ColorblindType NewType;
        public float Intensity;
    }

    public struct AccessibilitySettingChangedEvent
    {
        public string SettingName;
    }
}
