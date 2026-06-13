// ============================================================================
// RuleSystem.cs — Last Metro Station System
// ============================================================================
// 规则怪谈 (Rules Horror) engine. Defines rules that players must follow
// in specific station contexts. Violations trigger consequences.
// Rules are data-driven via RuleDefinition.
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using LastMetro.Events;
using LastMetro.Foundation;
using UnityEngine;

namespace LastMetro.Station
{
    /// <summary>
    /// When a rule is active / enforced.
    /// </summary>
    public enum RuleContext
    {
        Always,         // 全局 — always active
        InRoom,         // 房间内 — only in specific room type
        DuringAnomaly,  // 异常期间 — only when anomaly is active
        NearEntity,     // 实体附近 — only when entity is close
        OnEvent         // 事件触发 — activated by specific event
    }

    /// <summary>
    /// What happens when a rule is violated.
    /// </summary>
    public enum RuleConsequence
    {
        Warning,        // 警告 — subtle hint (screen shake, sound)
        SanityDrain,    // 理智下降 — reduce player sanity
        SpawnEntity,    // 生成实体 — spawn a hostile entity
        TeleportEntity, // 传送实体 — move entity closer
        InstantDeath    // 即死 — immediate kill
    }

    /// <summary>
    /// Severity of rule violation (affects consequence intensity).
    /// </summary>
    public enum RuleSeverity
    {
        Low,        // 低 — mild consequence
        Medium,     // 中 — moderate consequence
        High        // 高 — severe consequence
    }

    /// <summary>
    /// A single rule definition — data-driven.
    /// </summary>
    [System.Serializable]
    public class RuleDefinition
    {
        [Tooltip("Unique rule ID")]
        public string ruleId;

        [Tooltip("Display name")]
        public string ruleName;

        [Tooltip("Description shown to player")]
        [TextArea(2, 4)]
        public string description;

        [Tooltip("When this rule is active")]
        public RuleContext context;

        [Tooltip("What happens on violation")]
        public RuleConsequence consequence;

        [Tooltip("Severity level")]
        public RuleSeverity severity;

        [Tooltip("Room types where this rule applies (for InRoom context)")]
        public List<RoomType> targetRoomTypes;

        [Tooltip("Cooldown between violations (seconds)")]
        public float cooldown = 1.0f;

        public RuleDefinition()
        {
            targetRoomTypes = new List<RoomType>();
        }
    }

    /// <summary>
    /// Event published when a rule is violated.
    /// </summary>
    public readonly struct RuleViolationEvent
    {
        public readonly string RuleId;
        public readonly string RuleName;
        public readonly RuleConsequence Consequence;
        public readonly RuleSeverity Severity;
        public readonly int PlayerActorId;
        public readonly int RoomId;

        public RuleViolationEvent(string ruleId, string ruleName,
            RuleConsequence consequence, RuleSeverity severity,
            int playerActorId, int roomId)
        {
            RuleId = ruleId;
            RuleName = ruleName;
            Consequence = consequence;
            Severity = severity;
            PlayerActorId = playerActorId;
            RoomId = roomId;
        }
    }

    /// <summary>
    /// Event published when a rule becomes active/inactive.
    /// </summary>
    public readonly struct RuleActivationEvent
    {
        public readonly string RuleId;
        public readonly bool IsActive;

        public RuleActivationEvent(string ruleId, bool isActive)
        {
            RuleId = ruleId;
            IsActive = isActive;
        }
    }

    /// <summary>
    /// Tracks rule state and evaluates violations.
    /// </summary>
    public class RuleSystem
    {
        private readonly List<RuleDefinition> _rules = new();
        private readonly Dictionary<string, bool> _activeRules = new();
        private readonly Dictionary<string, float> _cooldowns = new();

        /// <summary>Time source — injectable for testing.</summary>
        private readonly System.Func<float> _getTime;

        public RuleSystem() : this(() => Time.time) { }

        public RuleSystem(System.Func<float> getTime)
        {
            _getTime = getTime;
        }

        // ----------------------------------------------------------------
        // Rule management
        // ----------------------------------------------------------------

        /// <summary>
        /// Registers a rule definition.
        /// </summary>
        public void AddRule(RuleDefinition rule)
        {
            if (rule == null || string.IsNullOrEmpty(rule.ruleId)) return;
            if (_rules.Any(r => r.ruleId == rule.ruleId)) return;

            _rules.Add(rule);
            _activeRules[rule.ruleId] = rule.context == RuleContext.Always;
        }

        /// <summary>
        /// Gets a rule by ID.
        /// </summary>
        public RuleDefinition GetRule(string ruleId)
        {
            return _rules.FirstOrDefault(r => r.ruleId == ruleId);
        }

        /// <summary>All registered rules.</summary>
        public IReadOnlyList<RuleDefinition> Rules => _rules;

        /// <summary>Number of registered rules.</summary>
        public int RuleCount => _rules.Count;

        /// <summary>Number of currently active rules.</summary>
        public int ActiveRuleCount => _activeRules.Count(kv => kv.Value);

        // ----------------------------------------------------------------
        // Activation
        // ----------------------------------------------------------------

        /// <summary>
        /// Checks if a specific rule is currently active.
        /// </summary>
        public bool IsRuleActive(string ruleId)
        {
            return _activeRules.TryGetValue(ruleId, out var active) && active;
        }

        /// <summary>
        /// Activates rules for a specific context.
        /// Called when player enters a room, anomaly starts, etc.
        /// </summary>
        public void ActivateRulesForContext(RuleContext context, int roomId = -1)
        {
            foreach (var rule in _rules)
            {
                if (rule.context == context)
                {
                    SetRuleActive(rule.ruleId, true);
                }
            }
        }

        /// <summary>
        /// Activates rules for a specific room type.
        /// </summary>
        public void ActivateRulesForRoomType(RoomType roomType)
        {
            foreach (var rule in _rules)
            {
                if (rule.context == RuleContext.InRoom &&
                    rule.targetRoomTypes.Contains(roomType))
                {
                    SetRuleActive(rule.ruleId, true);
                }
            }
        }

        /// <summary>
        /// Deactivates rules for a specific context.
        /// </summary>
        public void DeactivateRulesForContext(RuleContext context)
        {
            foreach (var rule in _rules)
            {
                if (rule.context == context)
                {
                    SetRuleActive(rule.ruleId, false);
                }
            }
        }

        /// <summary>
        /// Deactivates room-specific rules (player left the room).
        /// </summary>
        public void DeactivateRoomRules()
        {
            foreach (var rule in _rules)
            {
                if (rule.context == RuleContext.InRoom)
                {
                    SetRuleActive(rule.ruleId, false);
                }
            }
        }

        private void SetRuleActive(string ruleId, bool active)
        {
            if (_activeRules.ContainsKey(ruleId) && _activeRules[ruleId] == active)
                return;

            _activeRules[ruleId] = active;
            EventBus.Publish(new RuleActivationEvent(ruleId, active));
        }

        // ----------------------------------------------------------------
        // Violation
        // ----------------------------------------------------------------

        /// <summary>
        /// Reports a rule violation. Returns true if violation was processed.
        /// Respects cooldown — duplicate violations within cooldown are ignored.
        /// </summary>
        public bool ReportViolation(string ruleId, int playerActorId, int roomId)
        {
            var rule = GetRule(ruleId);
            if (rule == null) return false;
            if (!IsRuleActive(ruleId)) return false;

            // Check cooldown
            if (_cooldowns.TryGetValue(ruleId, out float lastTime))
            {
                if (_getTime() - lastTime < rule.cooldown)
                    return false;
            }

            _cooldowns[ruleId] = _getTime();

            EventBus.Publish(new RuleViolationEvent(
                rule.ruleId, rule.ruleName,
                rule.consequence, rule.severity,
                playerActorId, roomId));

            return true;
        }

        // ----------------------------------------------------------------
        // Query
        // ----------------------------------------------------------------

        /// <summary>
        /// Gets all rules that are active and apply to a specific room type.
        /// </summary>
        public IEnumerable<RuleDefinition> GetActiveRulesForRoom(RoomType roomType)
        {
            return _rules.Where(r =>
                IsRuleActive(r.ruleId) &&
                (r.context == RuleContext.Always ||
                 (r.context == RuleContext.InRoom && r.targetRoomTypes.Contains(roomType))));
        }

        /// <summary>
        /// Gets all rules with a specific consequence.
        /// </summary>
        public IEnumerable<RuleDefinition> GetRulesByConsequence(RuleConsequence consequence)
        {
            return _rules.Where(r => r.consequence == consequence);
        }

        // ----------------------------------------------------------------
        // Validation
        // ----------------------------------------------------------------

        /// <summary>
        /// Validates a rule definition. Returns issues.
        /// </summary>
        public static List<string> ValidateRule(RuleDefinition rule)
        {
            var issues = new List<string>();

            if (rule == null)
            {
                issues.Add("规则为空");
                return issues;
            }

            if (string.IsNullOrWhiteSpace(rule.ruleId))
                issues.Add("规则ID不能为空");

            if (string.IsNullOrWhiteSpace(rule.ruleName))
                issues.Add("规则名称不能为空");

            if (rule.context == RuleContext.InRoom && rule.targetRoomTypes.Count == 0)
                issues.Add("房间规则必须指定至少一个房间类型");

            if (rule.cooldown < 0)
                issues.Add("冷却时间不能为负数");

            return issues;
        }
    }
}
