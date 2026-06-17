// ============================================================================
// TutorialData — 教程系统数据定义
// 步骤、序列、触发条件、状态
// ============================================================================

using System;
using System.Collections.Generic;

namespace LastMetro.UI
{
    /// <summary>教程步骤状态</summary>
    public enum TutorialStepState
    {
        Locked,      // 未解锁
        Active,      // 当前激活
        Completed,   // 已完成
        Skipped      // 已跳过
    }

    /// <summary>教程触发条件类型</summary>
    public enum TutorialTriggerType
    {
        Immediate,       // 立即触发
        ActionPerformed, // 玩家执行特定动作
        ItemCollected,   // 收集物品
        RoomEntered,     // 进入房间
        TimeElapsed,     // 时间经过
        Custom           // 自定义条件
    }

    /// <summary>教程触发条件</summary>
    public struct TutorialTrigger
    {
        public TutorialTriggerType Type;
        public string ActionId;       // ActionPerformed时使用
        public string ItemId;         // ItemCollected时使用
        public string RoomId;         // RoomEntered时使用
        public float TimeSeconds;     // TimeElapsed时使用
        public string CustomCondition; // Custom时使用

        public static TutorialTrigger Immediate => new TutorialTrigger { Type = TutorialTriggerType.Immediate };

        public static TutorialTrigger OnAction(string actionId) => new TutorialTrigger
        {
            Type = TutorialTriggerType.ActionPerformed,
            ActionId = actionId
        };

        public static TutorialTrigger OnItemCollected(string itemId) => new TutorialTrigger
        {
            Type = TutorialTriggerType.ItemCollected,
            ItemId = itemId
        };

        public static TutorialTrigger OnRoomEntered(string roomId) => new TutorialTrigger
        {
            Type = TutorialTriggerType.RoomEntered,
            RoomId = roomId
        };

        public static TutorialTrigger OnTimeElapsed(float seconds) => new TutorialTrigger
        {
            Type = TutorialTriggerType.TimeElapsed,
            TimeSeconds = seconds
        };
    }

    /// <summary>教程步骤</summary>
    public sealed class TutorialStep
    {
        public string Id;
        public string TitleKey;        // 本地化键
        public string DescriptionKey;  // 本地化键
        public TutorialTrigger CompletionTrigger;
        public TutorialTrigger ActivationTrigger;
        public string[] Prerequisites; // 前置步骤ID
        public bool IsOptional;
        public bool CanBeSkipped;
        public string HighlightTarget; // UI高亮目标
        public float AutoCompleteTime; // 0=不自动完成

        public TutorialStep(string id)
        {
            Id = id;
            Prerequisites = Array.Empty<string>();
        }
    }

    /// <summary>教程序列</summary>
    public sealed class TutorialSequence
    {
        public string Id;
        public string Name;
        public List<TutorialStep> Steps;
        public bool Repeatable;
        public int Priority;

        public TutorialSequence(string id, string name)
        {
            Id = id;
            Name = name;
            Steps = new List<TutorialStep>();
        }

        public TutorialStep GetStep(string stepId)
        {
            return Steps.Find(s => s.Id == stepId);
        }
    }

    /// <summary>教程进度数据（可序列化）</summary>
    public struct TutorialProgress
    {
        public string SequenceId;
        public string CurrentStepId;
        public HashSet<string> CompletedSteps;
        public HashSet<string> SkippedSteps;
        public bool SequenceCompleted;
        public float StartTime;

        public TutorialProgress(string sequenceId)
        {
            SequenceId = sequenceId;
            CurrentStepId = null;
            CompletedSteps = new HashSet<string>();
            SkippedSteps = new HashSet<string>();
            SequenceCompleted = false;
            StartTime = 0f;
        }

        public bool IsStepCompleted(string stepId) => CompletedSteps.Contains(stepId);
        public bool IsStepSkipped(string stepId) => SkippedSteps.Contains(stepId);
    }
}
