# ADR-0010: Rule System Data Model and Violation Detection

## Status
Accepted

## Date
2026-06-12

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 2022.3 LTS |
| **Domain** | Gameplay / Rule Horror |
| **Knowledge Risk** | LOW — data-driven design, no engine-specific APIs |
| **References Consulted** | `design/gdd/rule-horror.md` |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | Verify ScriptableObject inheritance chain works with Unity serialization; verify EventBus struct events for rule violations |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (EventBus — rule violation events) |
| **Enables** | RuleHorror implementation, RuleReadingUI, SignageUI |
| **Blocks** | RuleSystem implementation |
| **Ordering Note** | ADR-0001 must be Accepted before this ADR |

## Context

末班地铁's core differentiating mechanic is the **Rule Horror** system. Each station has rules posted on walls — some true (violation causes penalty), some false (violation has no consequence). During anomaly states, rule meanings may change (inverted, extended, intensified, or nullified). The system must:

1. Manage rule state (discovered, verified, violated)
2. Detect violations against player actions
3. Apply penalties (sanity loss, consequence events)
4. Handle meaning changes during anomaly states
5. Support contradictory rules (two rules that conflict)

---

## Decision 1: Rule Data Model (ScriptableObject)

All rule content is data-driven via ScriptableObjects. The RuleSystem contains zero hardcoded rule text or logic.

```csharp
// Station-level rule set
[CreateAssetMenu(menuName = "LastMetro/StationRuleSet")]
public class StationRuleSet : ScriptableObject
{
    public string stationId;
    public RuleEntry[] rules;              // All rules for this station
    public RuleContradiction[] contradictions; // Explicit contradictions
    public RuleVariant[] variants;         // Different rule configurations for replayability
}

// Individual rule
[System.Serializable]
public class RuleEntry
{
    public string ruleId;                  // Unique ID
    public string fullRuleText;            // Display text on signage
    public string fragmentText;            // Partial text found as collectible
    public bool isTrueRule;                // True = violation causes penalty
    public RuleCondition condition;        // When this rule applies
    public RuleEffect effect;              // Penalty on violation
    public RuleMeaningChange meaningChange; // Anomaly state behavior
}

// Rule condition (when does this rule apply?)
[System.Serializable]
public class RuleCondition
{
    public RuleTriggerType triggerType;    // Location, Time, Action, Proximity, State
    public string targetId;                // Location ID, item ID, entity ID, etc.
    public float[] parameters;             // Numeric parameters (time, distance, etc.)
}

// Rule effect (what happens on violation?)
[System.Serializable]
public class RuleEffect
{
    public RuleSeverity severity;          // Warning, Danger, Critical, Fatal
    public float sanityPenalty;            // Sanity loss on violation
    public string consequenceEvent;        // EventBus event to publish
    public float delaySeconds;             // Delay before consequence (0 = immediate)
}

// Anomaly state meaning change
[System.Serializable]
public class RuleMeaningChange
{
    public RuleMeaningChangeType changeType; // None, Inverted, Extended, Intensified, Nullified
    public string abnormalRuleText;        // Replacement text (optional)
    public RuleEffect abnormalViolation;   // Override penalty (optional)
}

// Contradiction definition
[System.Serializable]
public class RuleContradiction
{
    public string ruleIdA;
    public string ruleIdB;
    public ContradictionType type;         // DirectOpposite, ConditionalConflict, ScopeOverlap
    public string resolutionHint;          // Hint for players (via fragments)
}
```

**Enums**:

```csharp
public enum RuleTriggerType { Location, Time, Action, Proximity, State }
public enum RuleSeverity { Warning = 0, Danger = 1, Critical = 2, Fatal = 3 }
public enum RuleMeaningChangeType { None, Inverted, Extended, Intensified, Nullified }
public enum ContradictionType { DirectOpposite, ConditionalConflict, ScopeOverlap }
public enum RuleVerificationStatus { Unverified, PartiallyVerified, ConfirmedTrue, ConfirmedFalse }
```

---

## Decision 2: Runtime Rule State

Each rule has runtime state tracking player knowledge and verification:

```csharp
public class RuleState
{
    public string RuleId;
    public RuleEntry Entry;

    // Player knowledge
    public bool IsDiscovered;              // Player has read this rule
    public bool IsFragmentCollected;       // Related fragment collected

    // Verification
    public RuleVerificationStatus Verification;
    public int ViolationCount;             // Cumulative violations
    public float LastViolationTime;

    // Anomaly effect
    public bool MeaningChanged;            // Active meaning change
}
```

**Per-player isolation**: Each player has their own `RuleState[]`. Rule discovery and verification are LOCAL — not synced. This creates information asymmetry (players must communicate via voice to share rule knowledge).

---

## Decision 3: Violation Detection Flow

```
Player performs action
    │
    ▼
RuleSystem.CheckViolation(playerId, action)
    │
    ├─ For each active rule:
    │   ├─ Rule not discovered → SKIP (no penalty for unknown rules)
    │   ├─ Condition not met → SKIP
    │   └─ Condition met → VIOLATION
    │
    ├─ Is this a true rule?
    │   ├─ Yes → ExecuteViolation(rule, playerId)
    │   └─ No → Publish FalseRuleViolated event (for stats/UI only)
    │
    └─ Publish RuleEvents.ViolationOccurred
```

**Key design**: Undiscovered rules are NEVER penalized. The system only evaluates rules the player has actually read. This ensures the game is about "reading and judging", not "random death".

---

## Decision 4: Penalty Execution

```csharp
public void ExecuteViolation(RuleEntry rule, string playerId)
{
    var effect = GetEffectiveEffect(rule);
    var state = GetRuleState(rule.ruleId, playerId);

    // Progressive severity: repeat violations escalate
    int effectiveSeverity = Mathf.Min(
        (int)effect.severity + state.ViolationCount,
        (int)RuleSeverity.Fatal
    );

    // Apply sanity penalty
    if (effect.sanityPenalty > 0)
    {
        float scaledPenalty = effect.sanityPenalty * GetSeverityMultiplier(effectiveSeverity);
        EventBus.Publish(new SanityEvents.SanityChanged
        {
            PlayerId = playerId,
            Amount = -scaledPenalty,
            Source = "rule_violation"
        });
    }

    // Publish consequence event (if configured)
    if (!string.IsNullOrEmpty(effect.consequenceEvent))
    {
        var consequenceData = new RuleEvents.ConsequenceTriggered
        {
            RuleId = rule.ruleId,
            PlayerId = playerId,
            Severity = (RuleSeverity)effectiveSeverity
        };

        if (effect.delaySeconds > 0)
            StartCoroutine(PublishDelayed(effect.delaySeconds, consequenceData));
        else
            EventBus.Publish(consequenceData);
    }

    // Record violation
    state.ViolationCount++;
    state.LastViolationTime = Time.time;

    // Broadcast violation to all players
    EventBus.Publish(new RuleEvents.ViolationOccurred
    {
        RuleId = rule.ruleId,
        PlayerId = playerId,
        Severity = (RuleSeverity)effectiveSeverity,
        IsTrueRule = true
    });
}
```

**Severity multipliers**:

| Severity | Sanity Multiplier | Example |
|----------|------------------|---------|
| Warning (0) | 1.0× | -5 sanity |
| Danger (1) | 1.5× | -15 sanity + hallucination |
| Critical (2) | 2.0× | -30 sanity + entity spawn |
| Fatal (3) | ∞ (instant death) | -100 sanity |

---

## Decision 5: Anomaly State Meaning Changes

When `AnomalyEvents.SwitchComplete` fires, the RuleSystem applies meaning changes:

```csharp
private void OnAnomalySwitchComplete(AnomalyEvents.SwitchComplete evt)
{
    foreach (var ruleState in _activeRuleStates)
    {
        if (ruleState.Entry.meaningChange == null) continue;
        if (ruleState.Entry.meaningChange.changeType == RuleMeaningChangeType.None) continue;

        ruleState.MeaningChanged = true;

        // Update signage (if abnormal text exists)
        if (!string.IsNullOrEmpty(ruleState.Entry.meaningChange.abnormalRuleText))
        {
            EventBus.Publish(new RuleEvents.RuleTextChanged
            {
                RuleId = ruleState.RuleId,
                NewText = ruleState.Entry.meaningChange.abnormalRuleText
            });
        }
    }
}
```

**Effective rule resolution**:

```csharp
private RuleEntry GetEffectiveRule(RuleEntry rule)
{
    if (!_isAnomalyActive || rule.meaningChange == null)
        return rule;

    return rule.meaningChange.changeType switch
    {
        RuleMeaningChangeType.Inverted => InvertRule(rule),
        RuleMeaningChangeType.Extended => ExtendRule(rule),
        RuleMeaningChangeType.Intensified => IntensifyRule(rule),
        RuleMeaningChangeType.Nullified => null, // Rule disabled
        _ => rule
    };
}
```

---

## Decision 6: Multiplayer Rule Synchronization

| Data | Synced? | Mechanism | Rationale |
|------|---------|-----------|-----------|
| Rule discovery (isDiscovered) | **No** | Local only | Information asymmetry — core design |
| Rule verification | **No** | Local only | Each player judges independently |
| Violation event | **Yes** | RPC broadcast | All players know who violated |
| Rule text change (anomaly) | **Yes** | EventBus | All players see signage change |
| Rule fragments | **No** | Local pickup | Each player finds different fragments |

**Violation broadcast** (via EventBus, bridged to RPC by NetworkManager):
```csharp
public struct RuleEvents
{
    public struct ViolationOccurred { public string RuleId; public string PlayerId; public RuleSeverity Severity; public bool IsTrueRule; }
    public struct FalseRuleViolated { public string RuleId; public string PlayerId; }
    public struct RuleDiscovered { public string RuleId; public string PlayerId; }
    public struct RuleVerified { public string RuleId; public string PlayerId; public RuleVerificationStatus Status; }
    public struct RuleTextChanged { public string RuleId; public string NewText; }
    public struct ConsequenceTriggered { public string RuleId; public string PlayerId; public RuleSeverity Severity; }
}
```

---

## Consequences

### Positive
- Fully data-driven — designers create rules via ScriptableObjects, no code changes
- Information asymmetry creates social tension — players must communicate
- Progressive penalty prevents exploit (repeat violation = escalating punishment)
- Meaning changes add cognitive horror — rules become unreliable during anomaly
- Undiscovered rules are safe — rewards exploration and reading

### Negative
- ScriptableObject chain is complex (StationRuleSet → RuleEntry → RuleCondition → RuleEffect → RuleMeaningChange)
- Contradiction detection is designer-configured, not automatic (natural language parsing is unreliable)
- Per-player rule state increases memory (4 players × N rules)

### Risks
| Risk | Severity | Likelihood | Mitigation |
|------|----------|------------|------------|
| Designer creates contradictory rules unintentionally | Medium | Medium | Editor validation tool to flag potential conflicts |
| Player exploits "undiscovered = safe" by never reading rules | Low | Low | Missing rules = missing information = harder gameplay |
| Meaning change confuses players more than intended | Medium | Medium | Playtest threshold; limit changes to 1-2 rules per station |

---

## Implementation Requirements

1. `RuleSystem` — MonoBehaviour: rule state management, violation detection, penalty execution
2. `StationRuleSet` — ScriptableObject: rule data container
3. `RuleEntry`, `RuleCondition`, `RuleEffect`, `RuleMeaningChange` — serializable data classes
4. `RuleState` — runtime per-player per-rule state
5. Editor validation tool — flags potential rule conflicts and missing data

## References

- `design/gdd/rule-horror.md` — Full GDD with violation mechanics, penalty system, multiplayer design
