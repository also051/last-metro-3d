// ============================================================================
// RuleBook.cs — Last Metro Station System
// ============================================================================
// 规则手册 (RuleBook) — 动态规则生成和管理。
// 根据站台类型、楼层难度、玩家表现生成规则组合。
// 规则模板 (RuleTemplate) 是数据驱动的，支持 ScriptableObject。
//
// 与 RuleSystem 的关系：
//   RuleBook 生成规则 → 注入 RuleSystem → RuleSystem 管理激活/违规
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LastMetro.Station
{
    /// <summary>
    /// 规则模板 — 数据驱动的规则定义。
    /// 可序列化为 ScriptableObject 或 JSON。
    /// </summary>
    [System.Serializable]
    public class RuleTemplate
    {
        [Tooltip("模板ID")]
        public string templateId;

        [Tooltip("规则名称")]
        public string ruleName;

        [Tooltip("规则描述")]
        [TextArea(2, 4)]
        public string description;

        [Tooltip("适用的站台类型")]
        public List<StationType> stationTypes = new();

        [Tooltip("适用的房间类型")]
        public List<RoomType> roomTypes = new();

        [Tooltip("规则上下文")]
        public RuleContext context;

        [Tooltip("违规后果")]
        public RuleConsequence consequence;

        [Tooltip("严重度")]
        public RuleSeverity severity;

        [Tooltip("最低楼层（难度门槛）")]
        public int minFloor;

        [Tooltip("最高楼层（不再出现）")]
        public int maxFloor = 99;

        [Tooltip("生成权重（越高越容易被选中）")]
        public float weight = 1f;

        [Tooltip("冷却时间（秒）")]
        public float cooldown = 2f;

        [Tooltip("是否为全局规则（Always）")]
        public bool isGlobal;

        /// <summary>
        /// 检查此模板是否适用于给定条件。
        /// </summary>
        public bool IsApplicable(StationType stationType, int floor)
        {
            if (floor < minFloor || floor > maxFloor) return false;
            if (stationTypes.Count > 0 && !stationTypes.Contains(stationType)) return false;
            return true;
        }

        /// <summary>
        /// 将模板转换为 RuleDefinition。
        /// </summary>
        public RuleDefinition ToRuleDefinition(string ruleId)
        {
            return new RuleDefinition
            {
                ruleId = ruleId,
                ruleName = ruleName,
                description = description,
                context = isGlobal ? RuleContext.Always : context,
                consequence = consequence,
                severity = severity,
                targetRoomTypes = new List<RoomType>(roomTypes),
                cooldown = cooldown
            };
        }
    }

    /// <summary>
    /// 规则手册 — 管理规则模板，根据条件生成规则。
    /// </summary>
    public class RuleBook
    {
        private readonly List<RuleTemplate> _templates = new();
        private readonly System.Random _rng;

        /// <summary>已注册的模板数量。</summary>
        public int TemplateCount => _templates.Count;

        public RuleBook(int seed = 0)
        {
            _rng = new System.Random(seed != 0 ? seed : System.Environment.TickCount);
        }

        // ----------------------------------------------------------------
        // 模板管理
        // ----------------------------------------------------------------

        /// <summary>
        /// 注册一个规则模板。
        /// </summary>
        public void AddTemplate(RuleTemplate template)
        {
            if (template == null || string.IsNullOrEmpty(template.templateId)) return;
            if (_templates.Any(t => t.templateId == template.templateId)) return;
            _templates.Add(template);
        }

        /// <summary>
        /// 批量注册模板。
        /// </summary>
        public void AddTemplates(IEnumerable<RuleTemplate> templates)
        {
            foreach (var t in templates) AddTemplate(t);
        }

        /// <summary>
        /// 获取模板。
        /// </summary>
        public RuleTemplate GetTemplate(string templateId)
        {
            return _templates.FirstOrDefault(t => t.templateId == templateId);
        }

        /// <summary>
        /// 获取所有模板。
        /// </summary>
        public IReadOnlyList<RuleTemplate> GetAllTemplates() => _templates;

        // ----------------------------------------------------------------
        // 规则生成
        // ----------------------------------------------------------------

        /// <summary>
        /// 根据条件生成一组规则。
        /// 从适用模板中按权重随机选择指定数量的规则。
        /// </summary>
        /// <param name="stationType">站台类型。</param>
        /// <param name="floor">当前楼层。</param>
        /// <param name="count">要生成的规则数量。</param>
        /// <returns>生成的规则定义列表。</returns>
        public List<RuleDefinition> GenerateRules(StationType stationType, int floor, int count)
        {
            var applicable = _templates
                .Where(t => t.IsApplicable(stationType, floor))
                .ToList();

            if (applicable.Count == 0) return new List<RuleDefinition>();

            var selected = WeightedSelect(applicable, count);
            var rules = new List<RuleDefinition>();

            for (int i = 0; i < selected.Count; i++)
            {
                string ruleId = $"rule_{stationType}_{floor}_{i}";
                rules.Add(selected[i].ToRuleDefinition(ruleId));
            }

            return rules;
        }

        /// <summary>
        /// 生成全局规则（Always context）。
        /// </summary>
        public List<RuleDefinition> GenerateGlobalRules(StationType stationType, int floor, int count)
        {
            var applicable = _templates
                .Where(t => t.IsApplicable(stationType, floor) && t.isGlobal)
                .ToList();

            if (applicable.Count == 0) return new List<RuleDefinition>();

            var selected = WeightedSelect(applicable, count);
            var rules = new List<RuleDefinition>();

            for (int i = 0; i < selected.Count; i++)
            {
                string ruleId = $"global_{stationType}_{floor}_{i}";
                rules.Add(selected[i].ToRuleDefinition(ruleId));
            }

            return rules;
        }

        /// <summary>
        /// 生成房间特定规则。
        /// </summary>
        public List<RuleDefinition> GenerateRoomRules(StationType stationType, int floor,
            RoomType roomType, int count)
        {
            var applicable = _templates
                .Where(t => t.IsApplicable(stationType, floor) &&
                            t.context == RuleContext.InRoom &&
                            t.roomTypes.Contains(roomType))
                .ToList();

            if (applicable.Count == 0) return new List<RuleDefinition>();

            var selected = WeightedSelect(applicable, count);
            var rules = new List<RuleDefinition>();

            for (int i = 0; i < selected.Count; i++)
            {
                string ruleId = $"room_{roomType}_{floor}_{i}";
                rules.Add(selected[i].ToRuleDefinition(ruleId));
            }

            return rules;
        }

        // ----------------------------------------------------------------
        // 查询
        // ----------------------------------------------------------------

        /// <summary>
        /// 获取适用于给定条件的模板。
        /// </summary>
        public IEnumerable<RuleTemplate> GetApplicableTemplates(StationType stationType, int floor)
        {
            return _templates.Where(t => t.IsApplicable(stationType, floor));
        }

        /// <summary>
        /// 获取给定后果类型的模板。
        /// </summary>
        public IEnumerable<RuleTemplate> GetTemplatesByConsequence(RuleConsequence consequence)
        {
            return _templates.Where(t => t.consequence == consequence);
        }

        /// <summary>
        /// 获取给定严重度的模板。
        /// </summary>
        public IEnumerable<RuleTemplate> GetTemplatesBySeverity(RuleSeverity severity)
        {
            return _templates.Where(t => t.severity == severity);
        }

        // ----------------------------------------------------------------
        // 内部
        // ----------------------------------------------------------------

        /// <summary>
        /// 按权重随机选择指定数量的模板（不重复）。
        /// </summary>
        private List<RuleTemplate> WeightedSelect(List<RuleTemplate> candidates, int count)
        {
            var pool = new List<RuleTemplate>(candidates);
            var selected = new List<RuleTemplate>();
            count = Mathf.Min(count, pool.Count);

            for (int i = 0; i < count && pool.Count > 0; i++)
            {
                float totalWeight = pool.Sum(t => t.weight);
                float roll = (float)_rng.NextDouble() * totalWeight;

                float cumulative = 0f;
                for (int j = 0; j < pool.Count; j++)
                {
                    cumulative += pool[j].weight;
                    if (roll <= cumulative)
                    {
                        selected.Add(pool[j]);
                        pool.RemoveAt(j);
                        break;
                    }
                }
            }

            return selected;
        }
    }

    // ====================================================================
    // RuleViolationTracker — 违规历史追踪
    // ====================================================================

    /// <summary>
    /// 追踪玩家违规历史，支持惩罚升级。
    /// </summary>
    public class RuleViolationTracker
    {
        private readonly Dictionary<int, List<ViolationRecord>> _playerViolations = new();

        /// <summary>
        /// 违规记录。
        /// </summary>
        public struct ViolationRecord
        {
            public string RuleId;
            public RuleConsequence Consequence;
            public RuleSeverity Severity;
            public float Timestamp;
            public int RoomId;
        }

        /// <summary>
        /// 记录一次违规。
        /// </summary>
        public void RecordViolation(int playerActorId, string ruleId,
            RuleConsequence consequence, RuleSeverity severity, float timestamp, int roomId)
        {
            if (!_playerViolations.ContainsKey(playerActorId))
                _playerViolations[playerActorId] = new List<ViolationRecord>();

            _playerViolations[playerActorId].Add(new ViolationRecord
            {
                RuleId = ruleId,
                Consequence = consequence,
                Severity = severity,
                Timestamp = timestamp,
                RoomId = roomId
            });
        }

        /// <summary>
        /// 获取玩家的违规历史。
        /// </summary>
        public IReadOnlyList<ViolationRecord> GetViolations(int playerActorId)
        {
            return _playerViolations.TryGetValue(playerActorId, out var list)
                ? list.AsReadOnly()
                : (IReadOnlyList<ViolationRecord>)System.Array.Empty<ViolationRecord>();
        }

        /// <summary>
        /// 获取玩家的违规总数。
        /// </summary>
        public int GetViolationCount(int playerActorId)
        {
            return _playerViolations.TryGetValue(playerActorId, out var list) ? list.Count : 0;
        }

        /// <summary>
        /// 获取玩家在特定规则上的违规次数。
        /// </summary>
        public int GetViolationCountForRule(int playerActorId, string ruleId)
        {
            if (!_playerViolations.TryGetValue(playerActorId, out var list)) return 0;
            return list.Count(v => v.RuleId == ruleId);
        }

        /// <summary>
        /// 获取玩家的最近一次违规。
        /// </summary>
        public ViolationRecord? GetLastViolation(int playerActorId)
        {
            if (!_playerViolations.TryGetValue(playerActorId, out var list) || list.Count == 0)
                return null;
            return list[list.Count - 1];
        }

        /// <summary>
        /// 计算惩罚升级倍率。
        /// 违规越多，惩罚越重。
        /// </summary>
        public float GetEscalationMultiplier(int playerActorId)
        {
            int count = GetViolationCount(playerActorId);
            // 每3次违规，惩罚增加25%
            return 1f + (count / 3) * 0.25f;
        }

        /// <summary>
        /// 检查玩家是否已多次违反同一规则。
        /// </summary>
        public bool IsRepeatOffender(int playerActorId, string ruleId, int threshold = 3)
        {
            return GetViolationCountForRule(playerActorId, ruleId) >= threshold;
        }

        /// <summary>
        /// 获取玩家违规统计。
        /// </summary>
        public ViolationStats GetStats(int playerActorId)
        {
            var violations = GetViolations(playerActorId);
            var stats = new ViolationStats
            {
                TotalViolations = violations.Count,
                ByConsequence = new Dictionary<RuleConsequence, int>(),
                BySeverity = new Dictionary<RuleSeverity, int>()
            };

            foreach (var v in violations)
            {
                if (!stats.ByConsequence.ContainsKey(v.Consequence))
                    stats.ByConsequence[v.Consequence] = 0;
                stats.ByConsequence[v.Consequence]++;

                if (!stats.BySeverity.ContainsKey(v.Severity))
                    stats.BySeverity[v.Severity] = 0;
                stats.BySeverity[v.Severity]++;
            }

            return stats;
        }

        /// <summary>
        /// 清除玩家的违规历史。
        /// </summary>
        public void Clear(int playerActorId)
        {
            _playerViolations.Remove(playerActorId);
        }

        /// <summary>
        /// 清除所有违规历史。
        /// </summary>
        public void ClearAll()
        {
            _playerViolations.Clear();
        }
    }

    /// <summary>
    /// 违规统计。
    /// </summary>
    public struct ViolationStats
    {
        public int TotalViolations;
        public Dictionary<RuleConsequence, int> ByConsequence;
        public Dictionary<RuleSeverity, int> BySeverity;
    }
}
