// ============================================================================
// DifficultyManager.cs — Last Metro Core
// ============================================================================
// Scales game difficulty based on floor progression and player performance.
// Provides multipliers consumed by other systems (entity speed, anomaly count,
// puzzle complexity, etc.).
// ============================================================================

using System.Collections.Generic;
using LastMetro.Events;
using LastMetro.Foundation;
using UnityEngine;

namespace LastMetro.Core
{
    /// <summary>
    /// Difficulty tier — maps to visual/audio cues.
    /// </summary>
    public enum DifficultyTier
    {
        Easy,       // 简单 — Floor 1-2, tutorial pace
        Normal,     // 正常 — Floor 3-5, standard challenge
        Hard,       // 困难 — Floor 6-8, increased pressure
        Nightmare,  // 噩梦 — Floor 9+, extreme
        Custom      // 自定义 — player overrides
    }

    /// <summary>
    /// Event published when difficulty changes.
    /// </summary>
    public readonly struct DifficultyChangedEvent
    {
        public readonly DifficultyTier OldTier;
        public readonly DifficultyTier NewTier;
        public readonly float Multiplier;

        public DifficultyChangedEvent(DifficultyTier oldTier, DifficultyTier newTier, float multiplier)
        {
            OldTier = oldTier;
            NewTier = newTier;
            Multiplier = multiplier;
        }
    }

    /// <summary>
    /// Scales difficulty across multiple dimensions.
    /// </summary>
    public class DifficultyManager
    {
        // Base multipliers at floor 1
        private const float BaseEntitySpeed = 1.0f;
        private const float BaseAnomalyIntensity = 0.3f;
        private const float BaseEntityCount = 1.0f;
        private const float BasePuzzleComplexity = 1.0f;
        private const float BaseSanityDrain = 1.0f;
        private const float BaseResourceScarcity = 1.0f;

        // Per-floor scaling
        private const float SpeedPerFloor = 0.08f;
        private const float AnomalyPerFloor = 0.07f;
        private const float EntityCountPerFloor = 0.15f;
        private const float PuzzlePerFloor = 0.1f;
        private const float SanityDrainPerFloor = 0.05f;
        private const float ResourcePerFloor = 0.05f;

        // Caps
        private const float MaxSpeedMultiplier = 2.5f;
        private const float MaxAnomalyIntensity = 1.0f;
        private const float MaxEntityCountMultiplier = 3.0f;
        private const float MaxPuzzleMultiplier = 2.0f;
        private const float MaxSanityDrainMultiplier = 2.5f;
        private const float MaxResourceMultiplier = 2.0f;

        private DifficultyTier _currentTier = DifficultyTier.Easy;
        private int _currentFloor;
        private float _performanceFactor = 1.0f; // 0.5-1.5 based on player skill

        public DifficultyManager() { }

        // ----------------------------------------------------------------
        // State
        // ----------------------------------------------------------------

        /// <summary>Current difficulty tier.</summary>
        public DifficultyTier CurrentTier => _currentTier;

        /// <summary>Current floor being evaluated.</summary>
        public int CurrentFloor => _currentFloor;

        /// <summary>Performance-adjusted multiplier.</summary>
        public float PerformanceFactor => _performanceFactor;

        // ----------------------------------------------------------------
        // Floor-based scaling
        // ----------------------------------------------------------------

        /// <summary>
        /// Updates difficulty for a new floor. Publishes event if tier changes.
        /// </summary>
        public void SetFloor(int floor)
        {
            _currentFloor = Mathf.Max(0, floor);
            var newTier = CalculateTier(_currentFloor);

            if (newTier != _currentTier)
            {
                var oldTier = _currentTier;
                _currentTier = newTier;
                EventBus.Publish(new DifficultyChangedEvent(oldTier, newTier, GetOverallMultiplier()));
            }
        }

        /// <summary>
        /// Adjusts performance factor based on player stats.
        /// Call after each floor completion.
        /// </summary>
        public void UpdatePerformance(int deaths, int anomaliesResolved, int puzzlesSolved)
        {
            // Fewer deaths + more resolved = better performance → lower factor
            float deathPenalty = deaths * 0.1f;
            float resolveBonus = (anomaliesResolved + puzzlesSolved) * 0.02f;

            _performanceFactor = Mathf.Clamp(1.0f - resolveBonus + deathPenalty, 0.5f, 1.5f);
        }

        // ----------------------------------------------------------------
        // Multiplier queries (consumed by other systems)
        // ----------------------------------------------------------------

        /// <summary>Entity speed multiplier.</summary>
        public float GetEntitySpeedMultiplier()
        {
            float base_val = BaseEntitySpeed + _currentFloor * SpeedPerFloor;
            return Mathf.Min(base_val * _performanceFactor, MaxSpeedMultiplier);
        }

        /// <summary>Anomaly intensity (0.0-1.0).</summary>
        public float GetAnomalyIntensity()
        {
            float base_val = BaseAnomalyIntensity + _currentFloor * AnomalyPerFloor;
            return Mathf.Min(base_val * _performanceFactor, MaxAnomalyIntensity);
        }

        /// <summary>Entity count multiplier (how many entities spawn).</summary>
        public float GetEntityCountMultiplier()
        {
            float base_val = BaseEntityCount + _currentFloor * EntityCountPerFloor;
            return Mathf.Min(base_val, MaxEntityCountMultiplier);
        }

        /// <summary>Puzzle complexity multiplier.</summary>
        public float GetPuzzleComplexityMultiplier()
        {
            float base_val = BasePuzzleComplexity + _currentFloor * PuzzlePerFloor;
            return Mathf.Min(base_val, MaxPuzzleMultiplier);
        }

        /// <summary>Sanity drain multiplier.</summary>
        public float GetSanityDrainMultiplier()
        {
            float base_val = BaseSanityDrain + _currentFloor * SanityDrainPerFloor;
            return Mathf.Min(base_val * _performanceFactor, MaxSanityDrainMultiplier);
        }

        /// <summary>Resource scarcity multiplier (higher = less resources).</summary>
        public float GetResourceScarcityMultiplier()
        {
            float base_val = BaseResourceScarcity + _currentFloor * ResourcePerFloor;
            return Mathf.Min(base_val, MaxResourceMultiplier);
        }

        /// <summary>Overall difficulty multiplier (for UI display).</summary>
        public float GetOverallMultiplier()
        {
            return (GetEntitySpeedMultiplier() + GetEntityCountMultiplier() +
                    GetSanityDrainMultiplier()) / 3f;
        }

        // ----------------------------------------------------------------
        // Tier info
        // ----------------------------------------------------------------

        /// <summary>Gets the floor threshold for a tier.</summary>
        public static int GetTierFloorThreshold(DifficultyTier tier)
        {
            return tier switch
            {
                DifficultyTier.Easy => 0,
                DifficultyTier.Normal => 3,
                DifficultyTier.Hard => 6,
                DifficultyTier.Nightmare => 9,
                _ => 0
            };
        }

        /// <summary>Gets the tier name in Chinese.</summary>
        public static string GetTierName(DifficultyTier tier)
        {
            return tier switch
            {
                DifficultyTier.Easy => "简单",
                DifficultyTier.Normal => "正常",
                DifficultyTier.Hard => "困难",
                DifficultyTier.Nightmare => "噩梦",
                DifficultyTier.Custom => "自定义",
                _ => "未知"
            };
        }

        private DifficultyTier CalculateTier(int floor)
        {
            if (floor >= 9) return DifficultyTier.Nightmare;
            if (floor >= 6) return DifficultyTier.Hard;
            if (floor >= 3) return DifficultyTier.Normal;
            return DifficultyTier.Easy;
        }
    }
}
