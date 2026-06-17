// ============================================================================
// AchievementEvents — 成就系统事件定义
// ============================================================================

using LastMetro.UI;

namespace LastMetro.UI.Events
{
    public struct AchievementUnlockedEvent
    {
        public string AchievementId;
        public string NameKey;
        public int PointValue;
        public AchievementCategory Category;
    }

    public struct AchievementProgressEvent
    {
        public string AchievementId;
        public float Progress;
        public long CurrentValue;
        public long TargetValue;
    }

    public struct AchievementRewardClaimedEvent
    {
        public string AchievementId;
        public string RewardId;
    }

    public struct AchievementStatChangedEvent
    {
        public string StatKey;
        public long OldValue;
        public long NewValue;
    }
}
