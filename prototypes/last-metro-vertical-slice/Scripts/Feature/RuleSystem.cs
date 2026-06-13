// VERTICAL SLICE - NOT FOR PRODUCTION
// Date: 2026-06-12
// Source: rule-horror GDD, ADR-0010

using UnityEngine;
using System.Collections.Generic;
using LastMetro.Foundation;
using LastMetro.Events;

namespace LastMetro.Feature
{
    /// <summary>
    /// Minimal rule system for VS: 2-3 rules with discovery and violation.
    /// Full ScriptableObject data model in production (ADR-0010).
    /// </summary>
    public class RuleSystem : MonoBehaviour
    {
        [System.Serializable]
        public class Rule
        {
            public int id;
            [TextArea] public string text;
            public bool isTrue;
            public bool discovered;
            public RuleSeverity lastViolation;
        }

        [Header("Rules")]
        [SerializeField] private List<Rule> _rules = new();

        private readonly Dictionary<int, Rule> _ruleLookup = new();

        private void Awake()
        {
            foreach (var rule in _rules)
                _ruleLookup[rule.id] = rule;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<RuleDiscoveredEvent>(OnRuleDiscovered);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<RuleDiscoveredEvent>(OnRuleDiscovered);
        }

        private void OnRuleDiscovered(RuleDiscoveredEvent evt)
        {
            if (_ruleLookup.TryGetValue(evt.RuleId, out var rule))
            {
                rule.discovered = true;
                Debug.Log($"[RuleSystem] Rule discovered: {evt.RuleText}");
            }
        }

        /// <summary>
        /// Called when player performs an action that may violate a rule.
        /// Only penalizes discovered rules.
        /// </summary>
        public void CheckViolation(int ruleId, bool actionMatchesRule)
        {
            if (!_ruleLookup.TryGetValue(ruleId, out var rule)) return;
            if (!rule.discovered) return; // Never penalize undiscovered rules

            bool violated = rule.isTrue ? !actionMatchesRule : actionMatchesRule;
            if (violated)
            {
                // Progressive severity
                rule.lastViolation = rule.lastViolation switch
                {
                    RuleSeverity.Warning => RuleSeverity.Danger,
                    RuleSeverity.Danger => RuleSeverity.Critical,
                    RuleSeverity.Critical => RuleSeverity.Fatal,
                    _ => RuleSeverity.Warning
                };
                EventBus.Publish(new RuleViolatedEvent(ruleId, rule.lastViolation));
                Debug.LogWarning($"[RuleSystem] Rule {ruleId} violated! Severity: {rule.lastViolation}");
            }
        }

        /// <summary>
        /// Get all discovered rules for UI display.
        /// </summary>
        public List<Rule> GetDiscoveredRules()
        {
            return _rules.FindAll(r => r.discovered);
        }
    }
}
