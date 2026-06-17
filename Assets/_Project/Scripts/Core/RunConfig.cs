// ============================================================================
// RunConfig.cs — Last Metro Core
// ============================================================================
// Configuration for a single run. Defines floor count, starting parameters,
// difficulty modifiers, and floor type distribution.
//
// Used by FloorManager to generate floor progression and by RunManager
// to validate transitions.
// ============================================================================

using System;
using UnityEngine;

namespace LastMetro.Core
{
    /// <summary>
    /// Floor type — determines station template and gameplay rules.
    /// </summary>
    public enum FloorType
    {
        Normal,     // 普通站 — standard gameplay
        Anomaly,    // 异常站 — elevated anomaly density
        Safe,       // 安全站 — rest area, no entities
        Boss,       // 终点站 — boss encounter or escape sequence
        Transition  // 过渡站 — corridor between stations
    }

    /// <summary>
    /// Configuration for a single floor in the run.
    /// </summary>
    [Serializable]
    public class FloorConfig
    {
        [Tooltip("楼层索引 (0-based)")]
        public int FloorIndex;

        [Tooltip("楼层类型")]
        public FloorType Type = FloorType.Normal;

        [Tooltip("是否为检查点楼层 (允许存档)")]
        public bool IsCheckpoint;

        [Tooltip("楼层目标 (通关条件)")]
        public string Objective = "";

        [Tooltip("自定义难度乘数 (0 = 使用全局默认)")]
        public float CustomDifficultyMultiplier;

        /// <summary>
        /// Create a default normal floor config.
        /// </summary>
        public static FloorConfig CreateNormal(int index)
        {
            return new FloorConfig
            {
                FloorIndex = index,
                Type = FloorType.Normal,
                IsCheckpoint = index % 3 == 0,
                Objective = "找到出口站台"
            };
        }

        /// <summary>
        /// Create an anomaly floor config.
        /// </summary>
        public static FloorConfig CreateAnomaly(int index)
        {
            return new FloorConfig
            {
                FloorIndex = index,
                Type = FloorType.Anomaly,
                IsCheckpoint = false,
                Objective = "识别并解决所有异常"
            };
        }

        /// <summary>
        /// Create a safe floor config (rest area).
        /// </summary>
        public static FloorConfig CreateSafe(int index)
        {
            return new FloorConfig
            {
                FloorIndex = index,
                Type = FloorType.Safe,
                IsCheckpoint = true,
                Objective = "休息与准备"
            };
        }

        /// <summary>
        /// Create a boss floor config (final station).
        /// </summary>
        public static FloorConfig CreateBoss(int index)
        {
            return new FloorConfig
            {
                FloorIndex = index,
                Type = FloorType.Boss,
                IsCheckpoint = false,
                Objective = "逃离终点站"
            };
        }
    }

    /// <summary>
    /// Complete run configuration. Defines the structure of a single run.
    /// </summary>
    [Serializable]
    public class RunConfig
    {
        [Tooltip("最大楼层数 (0 = 无限)")]
        public int MaxFloors = 10;

        [Tooltip("起始理智值")]
        public float StartingSanity = 100f;

        [Tooltip("是否启用无限模式")]
        public bool InfiniteMode;

        [Tooltip("安全站间隔 (每 N 层出现一次)")]
        public int SafeFloorInterval = 3;

        [Tooltip("异常站概率 (0-1)")]
        [Range(0f, 1f)]
        public float AnomalyFloorChance = 0.3f;

        [Tooltip("全局难度乘数")]
        public float DifficultyMultiplier = 1.0f;

        [Tooltip("是否启用检查点存档")]
        public bool CheckpointSaveEnabled = true;

        // ── Factory methods ──────────────────────────────────────────

        /// <summary>
        /// Create default run config for standard mode.
        /// </summary>
        public static RunConfig CreateStandard()
        {
            return new RunConfig
            {
                MaxFloors = 10,
                StartingSanity = 100f,
                InfiniteMode = false,
                SafeFloorInterval = 3,
                AnomalyFloorChance = 0.3f,
                DifficultyMultiplier = 1.0f,
                CheckpointSaveEnabled = true
            };
        }

        /// <summary>
        /// Create run config for infinite/endless mode.
        /// </summary>
        public static RunConfig CreateInfinite()
        {
            return new RunConfig
            {
                MaxFloors = 0, // 0 = unlimited
                StartingSanity = 100f,
                InfiniteMode = true,
                SafeFloorInterval = 4,
                AnomalyFloorChance = 0.4f,
                DifficultyMultiplier = 1.2f,
                CheckpointSaveEnabled = false
            };
        }

        /// <summary>
        /// Create run config for easy/tutorial mode.
        /// </summary>
        public static RunConfig CreateEasy()
        {
            return new RunConfig
            {
                MaxFloors = 5,
                StartingSanity = 120f,
                InfiniteMode = false,
                SafeFloorInterval = 2,
                AnomalyFloorChance = 0.15f,
                DifficultyMultiplier = 0.7f,
                CheckpointSaveEnabled = true
            };
        }

        /// <summary>
        /// Validate config consistency.
        /// </summary>
        public bool IsValid()
        {
            if (!InfiniteMode && MaxFloors <= 0) return false;
            if (StartingSanity <= 0f) return false;
            if (SafeFloorInterval <= 0) return false;
            if (DifficultyMultiplier <= 0f) return false;
            return true;
        }

        /// <summary>
        /// Get effective max floors (returns int.MaxValue for infinite).
        /// </summary>
        public int GetEffectiveMaxFloors()
        {
            return InfiniteMode ? int.MaxValue : MaxFloors;
        }
    }
}
