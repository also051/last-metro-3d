// ============================================================================
// StationContentGenerator.cs — Last Metro Station System
// ============================================================================
// 站台内容生成器 — 根据站台类型和楼层难度，自动生成规则、谜题、异常的组合。
// 统一的内容生成入口，连接 RuleBook + AnomalySystem + PuzzleBase。
//
// 生成流程：
//   1. 根据 StationType 和 floor 选择 ContentProfile
//   2. 用 RuleBook 生成规则
//   3. 用 AnomalySystem 注入异常
//   4. 在可用房间中放置谜题
//   5. 返回 StationContent（规则 + 谜题 + 异常统计）
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LastMetro.Station
{
    /// <summary>
    /// 站台内容配置 — 定义每种站台类型的内容偏好。
    /// </summary>
    [System.Serializable]
    public class ContentProfile
    {
        [Tooltip("站台类型")]
        public StationType stationType;

        [Tooltip("基础规则数量")]
        public int baseRuleCount = 3;

        [Tooltip("每层楼增加的规则数")]
        public float rulesPerFloor = 0.5f;

        [Tooltip("最大规则数")]
        public int maxRules = 8;

        [Tooltip("基础谜题数量")]
        public int basePuzzleCount = 1;

        [Tooltip("每层楼增加的谜题数")]
        public float puzzlesPerFloor = 0.3f;

        [Tooltip("最大谜题数")]
        public int maxPuzzles = 5;

        [Tooltip("谜题类型权重 (CodeLock:ItemCollection:Sequence:Environmental)")]
        public Vector4 puzzleTypeWeights = new Vector4(3, 2, 2, 1);

        [Tooltip("异常强度基础值")]
        public float baseAnomalyIntensity = 0.3f;

        [Tooltip("异常强度每层增长")]
        public float anomalyIntensityPerFloor = 0.05f;

        [Tooltip("最大异常强度")]
        public float maxAnomalyIntensity = 0.9f;

        [Tooltip("恐怖等级基础值")]
        public float baseTerrorLevel = 10f;

        [Tooltip("恐怖等级每层增长")]
        public float terrorPerFloor = 3f;

        [Tooltip("最大恐怖等级")]
        public float maxTerrorLevel = 80f;
    }

    /// <summary>
    /// 生成的站台内容结果。
    /// </summary>
    public class StationContent
    {
        public List<RuleDefinition> Rules = new();
        public List<PuzzleBase> Puzzles = new();
        public List<AnomalyInstance> Anomalies = new();
        public float TerrorLevel;
        public float AnomalyIntensity;
        public int Floor;
        public StationType StationType;

        /// <summary>总内容数量。</summary>
        public int TotalContent => Rules.Count + Puzzles.Count + Anomalies.Count;

        /// <summary>内容摘要。</summary>
        public override string ToString()
        {
            return $"[{StationType} F{Floor}] Rules:{Rules.Count} Puzzles:{Puzzles.Count} " +
                   $"Anomalies:{Anomalies.Count} Terror:{TerrorLevel:F0}";
        }
    }

    /// <summary>
    /// 站台内容生成器 — 统一的内容生成入口。
    /// </summary>
    public class StationContentGenerator
    {
        private readonly RuleBook _ruleBook;
        private readonly System.Random _rng;
        private readonly List<ContentProfile> _profiles = new();

        public StationContentGenerator(RuleBook ruleBook, int seed = 0)
        {
            _ruleBook = ruleBook;
            _rng = new System.Random(seed != 0 ? seed : System.Environment.TickCount);
        }

        // ----------------------------------------------------------------
        // 配置
        // ----------------------------------------------------------------

        /// <summary>
        /// 注册内容配置。
        /// </summary>
        public void AddProfile(ContentProfile profile)
        {
            if (profile == null) return;
            if (_profiles.Any(p => p.stationType == profile.stationType)) return;
            _profiles.Add(profile);
        }

        /// <summary>
        /// 批量注册配置。
        /// </summary>
        public void AddProfiles(IEnumerable<ContentProfile> profiles)
        {
            foreach (var p in profiles) AddProfile(p);
        }

        /// <summary>
        /// 获取配置。
        /// </summary>
        public ContentProfile GetProfile(StationType stationType)
        {
            return _profiles.FirstOrDefault(p => p.stationType == stationType);
        }

        /// <summary>
        /// 注册的配置数量。
        /// </summary>
        public int ProfileCount => _profiles.Count;

        // ----------------------------------------------------------------
        // 内容生成
        // ----------------------------------------------------------------

        /// <summary>
        /// 生成完整的站台内容。
        /// </summary>
        /// <param name="stationType">站台类型。</param>
        /// <param name="floor">当前楼层。</param>
        /// <param name="layout">站台布局（用于确定房间）。</param>
        /// <returns>生成的内容。</returns>
        public StationContent Generate(StationType stationType, int floor, StationLayout layout = null)
        {
            var profile = GetProfile(stationType)
                ?? GetDefaultProfile(stationType);

            var content = new StationContent
            {
                Floor = floor,
                StationType = stationType,
                AnomalyIntensity = CalculateAnomalyIntensity(profile, floor),
                TerrorLevel = CalculateTerrorLevel(profile, floor)
            };

            // Phase 1: Generate rules
            content.Rules = GenerateRules(profile, stationType, floor);

            // Phase 2: Generate puzzles (if layout available)
            if (layout != null)
            {
                content.Puzzles = GeneratePuzzles(profile, floor, layout);
            }

            // Phase 3: Generate anomalies (if layout available)
            if (layout != null)
            {
                content.Anomalies = GenerateAnomalies(content.AnomalyIntensity, layout);
            }

            return content;
        }

        /// <summary>
        /// 仅生成规则。
        /// </summary>
        public List<RuleDefinition> GenerateRules(ContentProfile profile,
            StationType stationType, int floor)
        {
            int count = CalculateCount(profile.baseRuleCount, profile.rulesPerFloor,
                floor, profile.maxRules);
            return _ruleBook.GenerateRules(stationType, floor, count);
        }

        /// <summary>
        /// 仅生成谜题。
        /// </summary>
        public List<PuzzleBase> GeneratePuzzles(ContentProfile profile, int floor,
            StationLayout layout)
        {
            int count = CalculateCount(profile.basePuzzleCount, profile.puzzlesPerFloor,
                floor, profile.maxPuzzles);

            var puzzles = new List<PuzzleBase>();
            var eligibleRooms = layout.Rooms
                .Where(r => r.RoomType != RoomType.Exit)
                .ToList();

            if (eligibleRooms.Count == 0) return puzzles;

            count = Mathf.Min(count, eligibleRooms.Count);

            for (int i = 0; i < count; i++)
            {
                int roomIdx = _rng.Next(0, eligibleRooms.Count);
                var room = eligibleRooms[roomIdx];
                eligibleRooms.RemoveAt(roomIdx);

                var puzzle = CreateRandomPuzzle(i, room.RoomId, floor, profile);
                puzzles.Add(puzzle);
            }

            return puzzles;
        }

        /// <summary>
        /// 仅生成异常。
        /// </summary>
        public List<AnomalyInstance> GenerateAnomalies(float intensity, StationLayout layout)
        {
            var anomalySystem = new AnomalySystem(intensity, _rng.Next());
            return anomalySystem.InjectForLayout(layout);
        }

        // ----------------------------------------------------------------
        // 计算
        // ----------------------------------------------------------------

        /// <summary>
        /// 计算基于楼层的内容数量。
        /// </summary>
        public static int CalculateCount(int baseCount, float perFloor, int floor, int max)
        {
            int count = Mathf.RoundToInt(baseCount + floor * perFloor);
            return Mathf.Clamp(count, 0, max);
        }

        /// <summary>
        /// 计算异常强度。
        /// </summary>
        public static float CalculateAnomalyIntensity(ContentProfile profile, int floor)
        {
            float intensity = profile.baseAnomalyIntensity + floor * profile.anomalyIntensityPerFloor;
            return Mathf.Clamp(intensity, 0f, profile.maxAnomalyIntensity);
        }

        /// <summary>
        /// 计算恐怖等级。
        /// </summary>
        public static float CalculateTerrorLevel(ContentProfile profile, int floor)
        {
            float terror = profile.baseTerrorLevel + floor * profile.terrorPerFloor;
            return Mathf.Clamp(terror, 0f, profile.maxTerrorLevel);
        }

        // ----------------------------------------------------------------
        // 谜题创建
        // ----------------------------------------------------------------

        /// <summary>
        /// 根据权重随机选择谜题类型并创建。
        /// </summary>
        private PuzzleBase CreateRandomPuzzle(int puzzleId, int roomId, int floor,
            ContentProfile profile)
        {
            var weights = profile.puzzleTypeWeights;
            float total = weights.x + weights.y + weights.z + weights.w;
            float roll = (float)_rng.NextDouble() * total;

            if (roll < weights.x)
                return CreateCodeLockPuzzle(puzzleId, roomId, floor);
            roll -= weights.x;

            if (roll < weights.y)
                return CreateItemCollectionPuzzle(puzzleId, roomId, floor);
            roll -= weights.y;

            if (roll < weights.z)
                return CreateSequencePuzzle(puzzleId, roomId, floor);

            return CreateEnvironmentalPuzzle(puzzleId, roomId, floor);
        }

        private PuzzleBase CreateCodeLockPuzzle(int puzzleId, int roomId, int floor)
        {
            // 4-digit code, more attempts on lower floors
            int maxAttempts = Mathf.Max(2, 4 - floor / 3);
            string code = (_rng.Next(0, 10000)).ToString("D4");
            return new CodeLockPuzzle(puzzleId, roomId, code, maxAttempts);
        }

        private PuzzleBase CreateItemCollectionPuzzle(int puzzleId, int roomId, int floor)
        {
            // 2-4 items depending on floor
            int itemCount = Mathf.Clamp(2 + floor / 3, 2, 4);
            var items = new List<string>();
            for (int i = 0; i < itemCount; i++)
            {
                items.Add($"item_{puzzleId}_{i}");
            }
            return new ItemCollectionPuzzle(puzzleId, roomId, items);
        }

        private PuzzleBase CreateSequencePuzzle(int puzzleId, int roomId, int floor)
        {
            // 2-5 steps depending on floor
            int stepCount = Mathf.Clamp(2 + floor / 2, 2, 5);
            var steps = new List<string>();
            for (int i = 0; i < stepCount; i++)
            {
                steps.Add($"step_{puzzleId}_{i}");
            }
            bool resetOnWrong = floor > 2; // Easier floors don't reset
            return new SequencePuzzle(puzzleId, roomId, steps, resetOnWrong);
        }

        private PuzzleBase CreateEnvironmentalPuzzle(int puzzleId, int roomId, int floor)
        {
            // 2-4 targets depending on floor
            int targetCount = Mathf.Clamp(2 + floor / 3, 2, 4);
            var targets = new List<string>();
            for (int i = 0; i < targetCount; i++)
            {
                targets.Add($"target_{puzzleId}_{i}");
            }
            return new EnvironmentalPuzzle(puzzleId, roomId, targets);
        }

        // ----------------------------------------------------------------
        // 默认配置
        // ----------------------------------------------------------------

        /// <summary>
        /// 获取默认配置（当未注册特定配置时使用）。
        /// </summary>
        public static ContentProfile GetDefaultProfile(StationType stationType)
        {
            return stationType switch
            {
                StationType.Transfer => new ContentProfile
                {
                    stationType = StationType.Transfer,
                    baseRuleCount = 3,
                    rulesPerFloor = 0.5f,
                    maxRules = 8,
                    basePuzzleCount = 2,
                    puzzlesPerFloor = 0.3f,
                    maxPuzzles = 5,
                    puzzleTypeWeights = new Vector4(3, 2, 2, 1),
                    baseAnomalyIntensity = 0.3f,
                    anomalyIntensityPerFloor = 0.05f,
                    maxAnomalyIntensity = 0.9f,
                    baseTerrorLevel = 15f,
                    terrorPerFloor = 3f,
                    maxTerrorLevel = 80f
                },
                StationType.Terminal => new ContentProfile
                {
                    stationType = StationType.Terminal,
                    baseRuleCount = 2,
                    rulesPerFloor = 0.3f,
                    maxRules = 5,
                    basePuzzleCount = 1,
                    puzzlesPerFloor = 0.2f,
                    maxPuzzles = 3,
                    puzzleTypeWeights = new Vector4(2, 3, 1, 1),
                    baseAnomalyIntensity = 0.2f,
                    anomalyIntensityPerFloor = 0.04f,
                    maxAnomalyIntensity = 0.7f,
                    baseTerrorLevel = 10f,
                    terrorPerFloor = 2f,
                    maxTerrorLevel = 60f
                },
                StationType.Abandoned => new ContentProfile
                {
                    stationType = StationType.Abandoned,
                    baseRuleCount = 4,
                    rulesPerFloor = 0.7f,
                    maxRules = 10,
                    basePuzzleCount = 2,
                    puzzlesPerFloor = 0.4f,
                    maxPuzzles = 6,
                    puzzleTypeWeights = new Vector4(2, 2, 3, 2),
                    baseAnomalyIntensity = 0.5f,
                    anomalyIntensityPerFloor = 0.07f,
                    maxAnomalyIntensity = 1.0f,
                    baseTerrorLevel = 25f,
                    terrorPerFloor = 5f,
                    maxTerrorLevel = 90f
                },
                StationType.Underground => new ContentProfile
                {
                    stationType = StationType.Underground,
                    baseRuleCount = 5,
                    rulesPerFloor = 0.8f,
                    maxRules = 12,
                    basePuzzleCount = 3,
                    puzzlesPerFloor = 0.5f,
                    maxPuzzles = 7,
                    puzzleTypeWeights = new Vector4(2, 2, 2, 3),
                    baseAnomalyIntensity = 0.6f,
                    anomalyIntensityPerFloor = 0.08f,
                    maxAnomalyIntensity = 1.0f,
                    baseTerrorLevel = 30f,
                    terrorPerFloor = 6f,
                    maxTerrorLevel = 100f
                },
                _ => new ContentProfile { stationType = stationType }
            };
        }

        /// <summary>
        /// 创建一个预配置的 StationContentGenerator（所有站台类型使用默认配置）。
        /// </summary>
        public static StationContentGenerator CreateDefault(RuleBook ruleBook, int seed = 0)
        {
            var generator = new StationContentGenerator(ruleBook, seed);
            generator.AddProfile(GetDefaultProfile(StationType.Transfer));
            generator.AddProfile(GetDefaultProfile(StationType.Terminal));
            generator.AddProfile(GetDefaultProfile(StationType.Abandoned));
            generator.AddProfile(GetDefaultProfile(StationType.Underground));
            return generator;
        }
    }
}
