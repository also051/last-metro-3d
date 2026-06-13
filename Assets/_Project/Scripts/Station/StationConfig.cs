// ============================================================================
// StationConfig.cs — Last Metro Station System
// ============================================================================
// ScriptableObject holding all station generation parameters.
// Validation methods ensure parameters stay within safe bounds.
// ============================================================================

using System.Collections.Generic;
using UnityEngine;

namespace LastMetro.Station
{
    /// <summary>
    /// Station archetype — affects layout rules and visual theme.
    /// </summary>
    public enum StationType
    {
        Transfer,   // 换乘站 — large, multiple platforms, complex layout
        Terminal,   // 终点站 — single platform, dead-end corridors
        Abandoned,  // 废弃站 — collapsed areas, dark zones
        Underground // 地下站 — deep, isolated, high anomaly density
    }

    /// <summary>
    /// Visual/tonal theme for the station environment.
    /// </summary>
    public enum StationTheme
    {
        Modern,     // 现代风格 — clean tiles, fluorescent lights
        Retro,      // 复古风格 — 80s/90s aesthetic, warm tones
        Abandoned,  // 废弃风格 — rust, decay, broken lights
        Horror      // 恐怖风格 — bloodstains, flickering, distortion
    }

    [CreateAssetMenu(fileName = "StationConfig", menuName = "LastMetro/Station Config")]
    public class StationConfig : ScriptableObject
    {
        [Header("Basic Info")]
        [Tooltip("Display name for this station")]
        public string stationName = "未命名站台";

        [Tooltip("Station archetype")]
        public StationType stationType = StationType.Transfer;

        [Tooltip("Visual theme")]
        public StationTheme theme = StationTheme.Modern;

        [Header("Layout")]
        [Tooltip("Grid width in cells (5-30)")]
        [Range(5, 30)]
        public int gridWidth = 15;

        [Tooltip("Grid height in cells (5-30)")]
        [Range(5, 30)]
        public int gridHeight = 15;

        [Tooltip("Number of rooms to generate (3-20)")]
        [Range(3, 20)]
        public int roomCount = 8;

        [Tooltip("Corridor width in grid units (1.0-3.0)")]
        [Range(1f, 3f)]
        public float corridorWidth = 1.5f;

        [Header("Gameplay")]
        [Tooltip("Anomaly intensity — 0.0 (none) to 1.0 (extreme)")]
        [Range(0f, 1f)]
        public float anomalyIntensity = 0.5f;

        [Tooltip("Puzzle density — 0.0 (none) to 1.0 (every room)")]
        [Range(0f, 1f)]
        public float puzzleDensity = 0.3f;

        [Tooltip("Entity spawn rate multiplier (0.1-3.0)")]
        [Range(0.1f, 3f)]
        public float entitySpawnRate = 1.0f;

        [Tooltip("Max simultaneous entities (1-10)")]
        [Range(1, 10)]
        public int maxEntities = 4;

        [Header("Atmosphere")]
        [Tooltip("Ambient light level — 0.0 (pitch dark) to 1.0 (bright)")]
        [Range(0f, 1f)]
        public float ambientLightLevel = 0.3f;

        [Header("Generation")]
        [Tooltip("Random seed — 0 = random each time")]
        public int seed;

        // ----------------------------------------------------------------
        // Validation
        // ----------------------------------------------------------------

        /// <summary>
        /// Validates all parameters and returns a list of issues.
        /// Empty list = valid.
        /// </summary>
        public List<string> Validate()
        {
            var issues = new List<string>();

            if (string.IsNullOrWhiteSpace(stationName))
                issues.Add("站台名称不能为空");
            else if (stationName.Length > 20)
                issues.Add("站台名称不能超过20个字符");

            if (gridWidth < 5 || gridWidth > 30)
                issues.Add("网格宽度必须在5-30之间");

            if (gridHeight < 5 || gridHeight > 30)
                issues.Add("网格高度必须在5-30之间");

            if (roomCount < 3 || roomCount > 20)
                issues.Add("房间数量必须在3-20之间");

            // Room count can't exceed total grid cells / 4 (minimum room = 2x2)
            int maxPossibleRooms = (gridWidth * gridHeight) / 4;
            if (roomCount > maxPossibleRooms)
                issues.Add($"房间数量({roomCount})超过网格容量({maxPossibleRooms})");

            if (corridorWidth < 1f || corridorWidth > 3f)
                issues.Add("走廊宽度必须在1.0-3.0之间");

            if (anomalyIntensity < 0f || anomalyIntensity > 1f)
                issues.Add("异常强度必须在0.0-1.0之间");

            if (puzzleDensity < 0f || puzzleDensity > 1f)
                issues.Add("解谜密度必须在0.0-1.0之间");

            if (entitySpawnRate < 0.1f || entitySpawnRate > 3f)
                issues.Add("实体生成速率必须在0.1-3.0之间");

            if (maxEntities < 1 || maxEntities > 10)
                issues.Add("最大实体数必须在1-10之间");

            if (ambientLightLevel < 0f || ambientLightLevel > 1f)
                issues.Add("环境光照必须在0.0-1.0之间");

            return issues;
        }

        /// <summary>
        /// Returns true if all parameters are valid.
        /// </summary>
        public bool IsValid => Validate().Count == 0;

        /// <summary>
        /// Clamps all parameters to valid ranges. Returns true if any value changed.
        /// </summary>
        public bool ClampToValid()
        {
            bool changed = false;

            int origW = gridWidth;
            int origH = gridHeight;
            int origR = roomCount;

            gridWidth = Mathf.Clamp(gridWidth, 5, 30);
            gridHeight = Mathf.Clamp(gridHeight, 5, 30);
            roomCount = Mathf.Clamp(roomCount, 3, 20);
            corridorWidth = Mathf.Clamp(corridorWidth, 1f, 3f);
            anomalyIntensity = Mathf.Clamp01(anomalyIntensity);
            puzzleDensity = Mathf.Clamp01(puzzleDensity);
            entitySpawnRate = Mathf.Clamp(entitySpawnRate, 0.1f, 3f);
            maxEntities = Mathf.Clamp(maxEntities, 1, 10);
            ambientLightLevel = Mathf.Clamp01(ambientLightLevel);

            // Ensure roomCount fits grid
            int maxRooms = (gridWidth * gridHeight) / 4;
            if (roomCount > maxRooms)
                roomCount = maxRooms;

            changed = (origW != gridWidth || origH != gridHeight || origR != roomCount);
            return changed;
        }

        /// <summary>
        /// Total grid area in cells.
        /// </summary>
        public int GridArea => gridWidth * gridHeight;

        /// <summary>
        /// Estimated playable area ratio (rooms + corridors vs total grid).
        /// </summary>
        public float EstimatedCoverage
        {
            get
            {
                // Each room ~4 cells avg, corridors fill ~30% of remaining
                float roomArea = roomCount * 4f;
                float corridorArea = (GridArea - roomArea) * 0.3f;
                return Mathf.Clamp01((roomArea + corridorArea) / GridArea);
            }
        }

        public override string ToString()
        {
            return $"StationConfig[{stationName}] {stationType}/{theme} " +
                   $"{gridWidth}x{gridHeight} Rooms:{roomCount} " +
                   $"Anomaly:{anomalyIntensity:F1} Puzzle:{puzzleDensity:F1}";
        }
    }
}
