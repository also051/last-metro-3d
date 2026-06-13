# ADR-0008: Post-Processing Multi-Source Blending

## Status
Accepted

## Date
2026-06-12

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 2022.3 LTS |
| **Domain** | Rendering / Post-Processing |
| **Knowledge Risk** | LOW — URP Volume system is well-documented |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`, `design/gdd/post-processing.md` |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | Verify URP Volume parameter runtime modification performance; verify dirty-flag optimization reduces CPU overhead |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (EventBus — post-processing events) |
| **Enables** | PostProcessing implementation, SanitySystem visual effects, AnomalySwitching visual effects |
| **Blocks** | PostProcessingManager implementation |
| **Ordering Note** | ADR-0001 must be Accepted before this ADR |

## Context

末班地铁's horror experience relies heavily on post-processing effects: chromatic aberration when sanity drops, color temperature shifts during anomaly switching, desaturation when entities approach, vignette when the flashlight is off. Multiple systems (SanitySystem, AnomalySwitching, EntitySystem, Flashlight, TerrorDirector) each need to drive different post-processing parameters simultaneously.

The challenge: when multiple systems affect the same parameter (e.g., both sanity and anomaly drive chromatic aberration), how do we resolve the final value? URP's Volume system is designed for spatial blending (indoor vs outdoor), not multi-source blending in the same space.

---

## Decision 1: Single Global Volume with Code-Driven Parameters

**One global URP Volume** with a single VolumeProfile. All parameter modifications happen via code, not via multiple Volume components.

```
Main Camera
    └── Global Volume (Priority: 100)
         └── Volume Profile
              ├── Chromatic Aberration (intensity: dynamic)
              ├── Vignette (intensity: dynamic)
              ├── Lens Distortion (intensity: dynamic)
              ├── Color Adjustments (temperature, tint, saturation, postExposure)
              ├── Bloom (intensity, threshold)
              ├── Film Grain (intensity)
              └── Depth of Field (focalLength)
```

**Why not multiple Volumes**: URP Volume blending is spatial (overlap zones). Multiple Volumes in the same space fight on priority, producing unpredictable results. A single Volume with code-driven parameters gives deterministic control over every channel.

---

## Decision 2: Effect Channel Architecture

Each URP post-processing parameter is an independent **effect channel**:

```csharp
public enum PostProcessChannel
{
    ChromaticAberration,  // 0.0–1.0
    Vignette,             // 0.0–1.0
    LensDistortion,       // -1.0–1.0
    ColorTemperature,     // -2000–2000
    ColorTint,            // -1.0–1.0
    Saturation,           // -100–100
    PostExposure,         // -5.0–5.0
    BloomIntensity,       // 0.0–5.0
    BloomThreshold,       // 0.0–5.0
    FilmGrain,            // 0.0–1.0
    FogDensity            // 0.0–1.0
}
```

---

## Decision 3: Effect Source Registration

Each upstream system registers as an **effect source** with its own channel intensities:

```csharp
public class EffectSource
{
    public string SourceId;        // "sanity", "anomaly", "entity", "flashlight", "terror"
    public int Priority;           // Higher = higher priority
    public float TransitionDuration; // Smoothstep transition time
    public Dictionary<PostProcessChannel, float> ChannelIntensities;
}
```

**Predefined sources**:

| Source | Priority | System | Channels |
|--------|----------|--------|----------|
| `sanity` | 10 | SanitySystem | ChromaticAberration, Vignette, LensDistortion, Saturation, FilmGrain |
| `anomaly` | 20 | AnomalySwitching | ColorTemperature, ColorTint, FogDensity, ChromaticAberration, Vignette |
| `entity` | 15 | EntitySystem | Saturation, FilmGrain, PostExposure |
| `flashlight` | 5 | Flashlight | Vignette, PostExposure |
| `terror` | 8 | TerrorDirector | BloomIntensity, FilmGrain, Vignette |
| `collapsed` | 100 | SanitySystem | All channels (override) |

**API**:
```csharp
// Register source (called once at system init)
PostProcessingManager.Instance.RegisterSource("sanity", priority: 10, transitionDuration: 0.3f);

// Update channel intensity (called when value changes)
PostProcessingManager.Instance.SetChannelIntensity("sanity", PostProcessChannel.ChromaticAberration, 0.15f);

// Batch update (more efficient for multi-channel sources)
PostProcessingManager.Instance.SetChannelIntensities("sanity", new Dictionary<PostProcessChannel, float>
{
    { PostProcessChannel.ChromaticAberration, 0.15f },
    { PostProcessChannel.Vignette, 0.1f }
});
```

---

## Decision 4: Max-Value Blending

When multiple sources affect the same channel, the **maximum value** wins:

```
For each channel C:
    if collapsed source is active:
        resolved[C] = collapsed[C]    // Collapse overrides everything
    else:
        resolved[C] = max(all active sources' values for C)
```

**Why max, not additive**:
- Additive causes oversaturation (chromatic aberration 0.6 + 0.4 = 1.0, screen is unreadable)
- Max guarantees effects never exceed a single source's designed maximum
- Designers can tune each source independently without combination explosion
- Matches player intuition: "the worst effect" determines what they see

---

## Decision 5: Smoothstep Transition Animation

All effect changes use smoothstep interpolation to avoid hard cuts:

```csharp
// Smoothstep: 3x² - 2x³
float Smoothstep(float x) => x * x * (3f - 2f * Mathf.Clamp01(x));

// Per-channel transition
V(t) = V_start + (V_target - V_start) × Smoothstep(t / T)
```

Each channel has independent transition state:

```csharp
private struct ChannelTransition
{
    public float CurrentValue;
    public float TargetValue;
    public float StartValue;
    public float ElapsedTime;
    public float Duration;
    public bool IsTransitioning;
}
```

**Transition durations**:

| Source | Duration | Rationale |
|--------|----------|-----------|
| sanity | 0.3s | Sanity changes fast, transition must keep up |
| anomaly | 1.5s | Anomaly switching is dramatic, transition should feel weighty |
| entity | 0.5s | Entity approach needs to be noticeable but not jarring |
| flashlight | 0.2s | Flashlight toggle should be snappy |
| terror | 1.0s | Atmosphere builds gradually |
| collapsed | 2.0s | Collapse is a slow vision constriction |

---

## Decision 6: Dirty-Flag Optimization

The PostProcessingManager does NOT update URP Volume every frame. It uses a dirty-flag pattern:

```csharp
private bool _isDirty;

public void SetChannelIntensity(string sourceId, PostProcessChannel channel, float intensity)
{
    // Update source's channel value
    _activeSources[sourceId].ChannelIntensities[channel] = intensity;
    _isDirty = true; // Mark dirty
}

private void LateUpdate()
{
    if (!_isDirty) return; // Skip if nothing changed

    // 1. Update all channel transitions
    foreach (var transition in _channelTransitions.Values)
        transition.Update(Time.deltaTime);

    // 2. Resolve final values (max blend)
    var resolved = ResolveAllChannels();

    // 3. Check if values actually changed from last frame
    if (!HasChanged(resolved)) { _isDirty = false; return; }

    // 4. Apply to URP Volume
    ApplyToVolume(resolved);

    // 5. Cache resolved values
    _lastResolvedValues = resolved;
    _isDirty = false;
}
```

**Expected savings**: ~70% of frames skip the update entirely (most frames have no source changes).

---

## Decision 7: Collapse State Special Handling

Collapse (sanity breakdown) is a special override, not a normal blend:

```
When collapse activates:
1. All standard channels → max values (vignette 1.0, chromatic aberration 1.0, grain 1.0)
2. Activate custom collapse shader (circular constriction + crack pattern)
3. Collapse uses priority 100 — overrides all other sources

When collapse deactivates:
1. Custom shader fades out (2.0s smoothstep)
2. All channels smoothstep transition back to normal resolved values
```

The collapse shader is a separate fullscreen pass (custom URP Renderer Feature), not part of the Volume system. It renders on top of the post-processing pipeline.

---

## Decision 8: Performance Budget

| Operation | Budget | Notes |
|-----------|--------|-------|
| Source collection + resolve | < 0.1ms | Simple max calculation over ~11 channels × ~6 sources |
| Transition animation update | < 0.2ms | Only dirty channels update |
| URP Volume parameter write | < 0.5ms | Batch write, skip zero-value channels |
| URP rendering (managed by URP) | < 1.2ms | Standard URP post-processing cost |
| **Total** | **< 2.0ms** | Within 16.6ms frame budget |

---

## Consequences

### Positive
- Deterministic blending — max-value strategy prevents oversaturation
- Independent source tuning — designers adjust each source without combination testing
- Dirty-flag optimization — 70% of frames skip post-processing updates
- Clean API — RegisterSource / SetChannelIntensity / UnregisterSource
- Collapse override is architecturally separate — doesn't pollute normal blending

### Negative
- Single Volume approach means no spatial post-processing variation (same effects everywhere in the station)
- Max-value blending can mask subtle effects (if anomaly sets chromatic aberration 0.3, sanity's 0.15 is invisible)
- Custom collapse shader requires a URP Renderer Feature — adds rendering pipeline complexity

### Risks
| Risk | Severity | Likelihood | Mitigation |
|------|----------|------------|------------|
| Max-value blending hides subtle effects | Medium | Medium | Designers aware of priority hierarchy; use different channels for overlapping sources |
| URP Volume parameter write is expensive | Low | Low | Dirty-flag + batch write; profile early |
| Collapse shader conflicts with URP | Low | Low | Use URP Renderer Feature injection point |

---

## Implementation Requirements

1. `PostProcessingManager` — singleton, source registry, dirty-flag update, Volume parameter writer
2. `EffectSource` — data class: sourceId, priority, channel intensities, transition duration
3. `ChannelTransition` — per-channel smoothstep interpolation state
4. `PostProcessChannel` — enum for all 11 channels
5. Collapse shader — custom URP Renderer Feature for circular constriction + cracks

## References

- `design/gdd/post-processing.md` — Full GDD with channel definitions, source priorities, transition durations
- `docs/architecture/architecture.md` — IPostProcessingManager interface
