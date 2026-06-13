# ADR-0009: DDA (Dynamic Difficulty Adjustment) Implementation

## Status
Accepted

## Date
2026-06-12

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 2022.3 LTS |
| **Domain** | Game Design / Difficulty |
| **Knowledge Risk** | LOW — pure math, no engine-specific APIs |
| **References Consulted** | `design/gdd/difficulty-manager.md` |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | Verify DDA formula produces reasonable values across edge cases (all deaths, no deaths, instant clear) |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | None — standalone feature layer module |
| **Enables** | DifficultyManager implementation |
| **Blocks** | EntitySystem (entity count/speed), SanitySystem (drain multiplier), RunFlow (countdown) |
| **Ordering Note** | No upstream ADR dependencies; can be implemented in parallel |

## Context

末班地铁 has a fixed 5-station difficulty arc (Tutorial → Easy → Medium → Hard → Boss). Each station has a base `DifficultyConfig` ScriptableObject defining entity count, speed, rule count, resource spawn rate, etc. The GDD requires a **Dynamic Difficulty Adjustment (DDA)** system that subtly adjusts parameters based on player performance, while preserving the designer's intended difficulty curve.

Key constraints:
- DDA is invisible to players (max ±15% adjustment)
- DDA affects numeric parameters only, not mechanic unlocks
- Adjustment is gradual (exponential smoothing across stations)
- DDA can be disabled entirely (for testing or player preference)

---

## Decision 1: DDA Architecture

**DDA is a modifier layer on top of base DifficultyConfig**, not a separate system.

```
DifficultyConfig (ScriptableObject, base values)
        │
        ▼
DifficultyManager.ApplyDDA(config)
        │
        ├─ Read ddaModifier (float, -0.15 to +0.15)
        ├─ Apply to eligible parameters
        └─ Return modified DifficultyConfig (runtime copy)
```

**Key design**: `GetCurrentConfig()` returns a **runtime copy** with DDA applied, not the original ScriptableObject. This ensures:
- ScriptableObject data is never mutated at runtime
- Multiple calls return consistent results
- DDA can be toggled without data corruption

---

## Decision 2: DDA Input Metrics

After each station completion, `DifficultyManager` receives a `StationResult` and computes a `performanceScore`:

```csharp
public struct StationResult
{
    public float TimeSpent;           // Actual exploration time (seconds)
    public int Deaths;                // Player deaths in this station
    public int RulesViolated;         // Rule violation count
    public float AvgSanityLoss;       // Team average sanity loss (0-100)
    public int PlayerCount;           // Active players (1-4)
}
```

**Performance score formula**:

```
performanceScore = w_time × timeRatio + w_death × deathRatio + w_rule × ruleRatio + w_sanity × sanityRatio
```

| Weight | Value | Metric |
|--------|-------|--------|
| w_time | 0.3 | Time ratio |
| w_death | 0.3 | Death ratio |
| w_rule | 0.2 | Rule violation ratio |
| w_sanity | 0.2 | Sanity loss ratio |

**Individual ratios**:

```csharp
// Time: 0.7x expected = perfect (1.0), 1.3x expected = terrible (0.0)
float timeRatio = Mathf.Clamp(1f - (actualTime / expectedTime - 0.7f) / 0.6f, 0f, 1f);

// Deaths: 0 deaths = 1.0, all dead = 0.0
float deathRatio = Mathf.Clamp(1f - (float)deaths / maxDeaths, 0f, 1f);

// Rules: 0 violations = 1.0, max violations = 0.0
float maxViolations = ruleCount * 2f;
float ruleRatio = Mathf.Clamp(1f - violations / maxViolations, 0f, 1f);

// Sanity: low loss = 1.0, high loss = 0.0
float sanityRatio = Mathf.Clamp(1f - avgSanityLoss / sanityLossThreshold, 0f, 1f);
```

**Missing data handling**: If a metric is unavailable (e.g., Tutorial station has no countdown → no timeRatio), its weight is redistributed proportionally among available metrics.

---

## Decision 3: DDA Modifier Calculation

```csharp
// Raw modifier: performanceScore 0.5 = no change, 1.0 = easier, 0.0 = harder
float rawModifier = ddaMaxAdjustment * (0.5f - performanceScore);

// Exponential smoothing with previous value
ddaModifier = Mathf.Lerp(ddaModifier, rawModifier, ddaSmoothingFactor);

// Clamp to bounds
ddaModifier = Mathf.Clamp(ddaModifier, -ddaMaxAdjustment, ddaMaxAdjustment);
```

**Parameters**:

| Parameter | Default | Range | Description |
|-----------|---------|-------|-------------|
| ddaMaxAdjustment | 0.15 | 0.05–0.30 | Maximum ±% adjustment |
| ddaSmoothingFactor | 0.3 | 0.1–0.5 | How fast DDA responds (0 = never, 1 = instant) |
| sanityLossThreshold | 50.0 | 40–60 | Expected sanity loss per station |

**Worked example**:
- performanceScore = 0.66 (slightly above average)
- rawModifier = 0.15 × (0.5 - 0.66) = 0.15 × (-0.16) = -0.024 (slightly harder)
- Previous ddaModifier = 0.0, smoothing = 0.3
- New ddaModifier = Lerp(0.0, -0.024, 0.3) = -0.007 (very slight increase in difficulty)

---

## Decision 4: DDA Parameter Application

DDA modifier applies to eligible parameters via **multiplicative correction**:

```csharp
private DifficultyConfig ApplyDDA(DifficultyConfig baseConfig)
{
    if (!ddaEnabled) return baseConfig;

    // Create runtime copy
    var config = ScriptableObject.CreateInstance<DifficultyConfig>();
    JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(baseConfig), config);

    // Apply DDA to eligible parameters
    config.MaxEntityCount = baseConfig.MaxEntityCount + Mathf.RoundToInt(ddaModifier * 2f);
    config.EntitySpeedMultiplier = baseConfig.EntitySpeedMultiplier * (1f + ddaModifier);
    config.ResourceSpawnMultiplier = baseConfig.ResourceSpawnMultiplier * (1f - ddaModifier);
    config.SanityDrainMultiplier = baseConfig.SanityDrainMultiplier * (1f + ddaModifier);
    config.CountdownMultiplier = baseConfig.CountdownMultiplier * (1f - ddaModifier);

    return config;
}
```

**Eligible parameters** (DDA adjusts):

| Parameter | Effect of positive ddaModifier (player performing well) |
|-----------|-------------------------------------------------------|
| MaxEntityCount | +1 entity max (rounded) |
| EntitySpeedMultiplier | Faster entities |
| ResourceSpawnMultiplier | Fewer resources |
| SanityDrainMultiplier | Faster sanity drain |
| CountdownMultiplier | Tighter countdown |

**Protected parameters** (DDA never touches):

| Parameter | Why Protected |
|-----------|--------------|
| RuleCount | Narrative/mechanic design anchor |
| MaxContradictingRules | Cognitive threat design |
| RuleComplexity | Progression curve anchor |
| Entity type unlocks | Mimic at station 3, Hunter at station 4 — design intent |

---

## Decision 5: DDA Lifecycle

```
RunManager.BeginRun()
    └─ DifficultyManager.InitializeRun()
        └─ ddaModifier = 0, metrics cleared

RunManager completes station N
    └─ DifficultyManager.ReportStationResult(result)
        └─ RecalculateDDA(result)
            └─ Compute performanceScore → rawModifier → smooth → clamp

RunManager starts station N+1
    └─ DifficultyManager.GetCurrentConfig()
        └─ ApplyDDA(stationConfigs[N+1])
            └─ Return modified config with ddaModifier applied
```

**DDA resets each run** — no cross-run persistence. Each run starts fresh.

---

## Decision 6: DDA Toggle

```csharp
// In DifficultyManager
[SerializeField] private bool ddaEnabled = true;

public void SetDDAEnabled(bool enabled)
{
    ddaEnabled = enabled;
    if (!enabled) ddaModifier = 0f; // Reset modifier when disabled
}
```

**Use cases for disabling**:
- Debug/testing: verify base difficulty curve
- Player preference: "story mode" (disable DDA, lower base difficulty)
- Speedrun mode: consistent difficulty for leaderboard fairness

---

## Consequences

### Positive
- Invisible to players — ±15% max, gradual smoothing
- Preserves designer intent — protected parameters ensure mechanic progression
- Simple implementation — pure math, no complex systems
- Togglable — can be disabled for testing or player preference
- Per-run isolation — no cross-run state leakage

### Negative
- ScriptableObject copy on every `GetCurrentConfig()` call (GC pressure)
- DDA only responds after station completion — cannot adjust mid-station
- ±15% may be too subtle for struggling players (or too noticeable for experts)

### Risks
| Risk | Severity | Likelihood | Mitigation |
|------|----------|------------|------------|
| ScriptableObject copy GC pressure | Low | Every config query | Cache config per station, invalidate on DDA change |
| DDA oscillation between stations | Low | Medium | Smoothing factor (0.3) prevents rapid swings |
| Player perceives DDA as "unfair" | Low | Low | ±15% is within perceptual threshold; horror masks it |

---

## Implementation Requirements

1. `DifficultyManager` — MonoBehaviour: DDA calculation, config application, lifecycle
2. `DifficultyConfig` — ScriptableObject: per-station base values
3. `StationResult` — struct: station completion data
4. `PerformanceMetrics` — internal: running DDA state

## References

- `design/gdd/difficulty-manager.md` — Full GDD with formulas, base values, DDA parameters
