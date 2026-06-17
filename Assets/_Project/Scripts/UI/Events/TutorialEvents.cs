// ============================================================================
// TutorialEvents — 教程系统事件定义
// ============================================================================

using LastMetro.UI;

namespace LastMetro.UI.Events
{
    public struct TutorialStepActivatedEvent
    {
        public string SequenceId;
        public string StepId;
        public string TitleKey;
        public string HighlightTarget;
    }

    public struct TutorialStepCompletedEvent
    {
        public string SequenceId;
        public string StepId;
    }

    public struct TutorialSequenceCompletedEvent
    {
        public string SequenceId;
        public int TotalSteps;
        public int SkippedSteps;
    }

    public struct HintShownEvent
    {
        public string HintId;
        public string TextKey;
        public HintPriority Priority;
    }

    public struct HintDismissedEvent
    {
        public string HintId;
    }
}
