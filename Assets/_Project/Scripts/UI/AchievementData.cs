// ============================================================================
// AchievementData — 成就系统数据定义
// 成就类型、条件、奖励、状态
// ============================================================================

using System;
using System.Collections.Generic;

namespace LastMetro.UI
{
    /// <summary>成就类别</summary>
    public enum AchievementCategory
    {
        Exploration,    // 探索
        Survival,       // 生存
        Puzzle,         // 解谜
        Social,         // 社交
        Combat,         // 战斗
        Collection,     // 收集
        Secret          // 隐藏
    }

    /// <summary>成就条件类型</summary>
    public enum AchievementConditionType
    {
        Counter,        // 计数达到目标
        Flag,           // 布尔标记
        Statistic,      // 统计值达到目标
        Composite,      // 多条件组合（AND）
        Any             // 多条件组合（OR）
    }

    /// <summary>成就解锁条件</summary>
    public struct AchievementCondition
    {
        public AchievementConditionType Type;
        public string StatKey;        // 统计键名
        public long TargetValue;      // 目标值
        public string[] SubConditions; // 子条件ID（Composite/Any时使用）

        public static AchievementCondition Counter(string statKey, long target) => new AchievementCondition
        {
            Type = AchievementConditionType.Counter,
            StatKey = statKey,
            TargetValue = target
        };

        public static AchievementCondition Flag(string statKey) => new AchievementCondition
        {
            Type = AchievementConditionType.Flag,
            StatKey = statKey,
            TargetValue = 1
        };

        public static AchievementCondition Statistic(string statKey, long target) => new AchievementCondition
        {
            Type = AchievementConditionType.Statistic,
            StatKey = statKey,
            TargetValue = target
        };

        public static AchievementCondition Composite(params string[] conditionIds) => new AchievementCondition
        {
            Type = AchievementConditionType.Composite,
            SubConditions = conditionIds
        };

        public static AchievementCondition Any(params string[] conditionIds) => new AchievementCondition
        {
            Type = AchievementConditionType.Any,
            SubConditions = conditionIds
        };
    }

    /// <summary>成就定义</summary>
    public sealed class AchievementDefinition
    {
        public string Id;
        public string NameKey;          // 本地化键
        public string DescriptionKey;   // 本地化键
        public string IconId;           // 图标资源ID
        public AchievementCategory Category;
        public AchievementCondition Condition;
        public bool Hidden;             // 未解锁时是否隐藏
        public int PointValue;          // 成就点数
        public string RewardId;         // 奖励ID（可选）

        public AchievementDefinition(string id)
        {
            Id = id;
            Category = AchievementCategory.Exploration;
        }
    }

    /// <summary>成就运行时状态</summary>
    public enum AchievementState
    {
        Locked,     // 未解锁（条件未满足）
        Unlocked,   // 已解锁
        Rewarded    // 已领取奖励
    }

    /// <summary>成就运行时数据</summary>
    public struct AchievementRuntime
    {
        public string AchievementId;
        public AchievementState State;
        public float Progress;       // 0-1 进度百分比
        public long CurrentValue;    // 当前计数/统计值
        public float UnlockTime;     // 解锁时间戳

        public AchievementRuntime(string id)
        {
            AchievementId = id;
            State = AchievementState.Locked;
            Progress = 0f;
            CurrentValue = 0;
            UnlockTime = -1f;
        }
    }

    /// <summary>成就统计快照</summary>
    public struct AchievementStats
    {
        public int TotalAchievements;
        public int UnlockedCount;
        public int TotalPoints;
        public int EarnedPoints;
        public float CompletionRatio;
    }
}
