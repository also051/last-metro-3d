# ADR-0012: Entity Visual Shader Pipeline

## Status
Accepted

## Date
2026-06-12

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 2022.3 LTS |
| **Domain** | Rendering / Shaders |
| **Knowledge Risk** | LOW — URP Shader Graph is well-documented |
| **References Consulted** | `design/gdd/entity-visuals.md` |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | Verify custom URP lighting model works with Shader Graph; verify LOD group performance with 2-4 entities |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0007 (Entity AI — entity state drives visual parameters) |
| **Enables** | EntityVisuals implementation |
| **Blocks** | Watcher visual implementation |
| **Ordering Note** | ADR-0007 must be Accepted before this ADR (entity state sync drives visuals) |

## Context

末班地铁's entities (Watcher, Mimic, Hunter) need distinctive visual identities that communicate gameplay information through appearance alone. The GDD defines:

- **Watcher**: Humanoid silhouette, reverse-jointed limbs, faceless (noise texture), faint red eye glow, unaffected by flashlight
- **Mimic** (Phase 3): Imperfect copy of a teammate — subtle asymmetry
- **Hunter** (Phase 3): Blurred black afterimage, motion trails

The visual system must:
1. Render entity state visually (Frozen = pulsing, Hunting = moving, Attacking = lunge)
2. Support LOD (distance-based quality reduction)
3. Work within URP's rendering pipeline
4. Stay within performance budget (15K-22K triangles per entity)

---

## Decision 1: Custom URP Shaders via Shader Graph

Each entity type has dedicated shaders built with **URP Shader Graph**:

| Entity | Shader | Purpose |
|--------|--------|---------|
| Watcher | `WatcherBody` | Custom lighting model (ignores scene lights) |
| Watcher | `WatcherFace` | Procedural noise mask + eye glow |
| Watcher | `WatcherFreeze` | Pulsing emissive during Frozen state |
| All | `EntityBase` | Common entity rendering features (LOD, distance fade) |

**Why Shader Graph, not hand-written HLSL**: Shader Graph provides visual debugging, URP integration, and team accessibility. Custom HLSL is only needed if Shader Graph cannot express the custom lighting model (see Decision 2).

---

## Decision 2: Watcher Custom Lighting Model

The Watcher's body shader **ignores scene lighting** (including player flashlights). This is a deliberate design choice: the flashlight is the player's "safety source", and the Watcher being unaffected reinforces "it's not under your control."

**Implementation approach**:
- Use a **Custom Function node** in Shader Graph that replaces the standard PBR lighting
- The custom function outputs a flat base color with minimal light response
- Emissive channel is used for eye glow and freeze pulse (always visible, even in darkness)

```csharp
// Custom Function: WatcherLighting
// Inputs: BaseColor, Smoothness, Normal
// Outputs: FinalColor
void WatcherLighting_float(float3 BaseColor, float Smoothness, float3 Normal, out float3 FinalColor)
{
    // Ignore scene lights — use flat shading with slight rim light
    float3 viewDir = normalize(_WorldSpaceCameraPos - IN.positionWS);
    float rim = pow(1.0 - saturate(dot(Normal, viewDir)), 3.0);

    FinalColor = BaseColor * 0.3 + rim * 0.1; // Very dark, slight edge highlight
}
```

**Why not fully unlit**: A completely flat shader looks "gamey". The subtle rim light gives the Watcher a sense of volume without relying on scene lighting.

---

## Decision 3: Face Noise Shader

The Watcher's face uses **procedural Perlin noise** as a dynamic mask — players can never clearly see its "face":

```csharp
// WatcherFace shader: noise-based face mask
void WatcherFace_float(float2 UV, float NoiseScale, float NoiseIntensity, float Time, out float Alpha, out float3 GlowColor)
{
    // Perlin noise sampling
    float noise = PerlinNoise(UV * NoiseScale + Time * 0.1);

    // Face region alpha (noise-masked)
    Alpha = saturate(noise * NoiseIntensity);

    // Eye glow points (two small emissive spots)
    float2 eyeL = float2(0.35, 0.6);
    float2 eyeR = float2(0.65, 0.6);
    float eyeDist = min(distance(UV, eyeL), distance(UV, eyeR));
    float eyeGlow = smoothstep(0.05, 0.02, eyeDist) * 2.0; // Small bright spots

    GlowColor = float3(1.0, 0.2, 0.0) * eyeGlow; // Red-orange glow
}
```

**Design**: The noise shifts slowly over time, creating a "you can't quite see it" effect. Eye glow points are always visible (even in darkness) via emissive.

---

## Decision 4: Freeze Pulse Effect

When the Watcher is in Frozen state (being watched), its body emits a subtle pulsing glow:

```csharp
// WatcherFreeze shader: pulsing emissive during Frozen state
void FreezePulse_float(float PulseSpeed, float3 PulseColor, float Time, out float3 Emissive)
{
    float pulse = sin(Time * PulseSpeed * 2.0 * 3.14159) * 0.5 + 0.5; // 0-1 oscillation
    Emissive = PulseColor * pulse * 0.3; // Subtle, not blinding
}
```

**Parameter sync**: `PulseSpeed` and `PulseColor` are driven by the entity's state (synced via ADR-0007). When entity transitions to Frozen, the material property is set; when leaving Frozen, it's cleared.

---

## Decision 5: LOD Strategy

Each entity uses Unity **LOD Group** with 3 levels:

| LOD | Distance | Triangle % | Quality |
|-----|----------|-----------|---------|
| LOD 0 | < 10m | 100% (15K-22K) | Full detail, all shader features |
| LOD 1 | 10-25m | 50% | Reduced hand/face detail, simplified shaders |
| LOD 2 | 25-50m | 25% | Simplified limbs, basic shader |
| Culled | > 50m | 0% | Not rendered (AI still runs on Host) |

**LOD transitions**: Use `LODGroup` with cross-fade for smooth transitions. No hard pops.

**Budget**: With 4 entities at LOD 0 (worst case), total = 4 × 22K = 88K triangles. Well within the 500K visible triangle budget.

---

## Decision 6: State-Driven Visual Parameters

Entity visual state is driven by the entity's game state (from ADR-0007):

| Entity State | Visual Effect |
|-------------|---------------|
| Dormant | Not rendered |
| Spawning | Fade-in (alpha 0→1 over 1s) |
| Idle | Static pose, subtle idle animation |
| Hunting | Walking animation, forward lean |
| Frozen | Freeze pulse shader, trembling animation |
| Attacking | Lunge animation, flash effect |
| Despawn | Dissolve shader (alpha 1→0 over 1s) |

**Material property updates** happen on the client when receiving state changes via RPC:

```csharp
// In EntityRenderer (client-side)
public void OnStateChanged(EntityState oldState, EntityState newState)
{
    switch (newState)
    {
        case EntityState.Frozen:
            _bodyMaterial.SetFloat("_PulseSpeed", 1.5f);
            _bodyMaterial.SetColor("_PulseColor", new Color(0.4f, 0, 0));
            break;
        case EntityState.Despawn:
            StartCoroutine(DissolveOverTime(1.0f));
            break;
        // ...
    }
}
```

---

## Consequences

### Positive
- Custom lighting model creates distinctive visual identity (unaffected by flashlight)
- Procedural noise face ensures players can never fully "see" the Watcher — maintains horror
- LOD strategy keeps performance within budget even with 4 entities
- Shader Graph provides visual editing and URP integration
- State-driven visuals are clean and data-driven

### Negative
- Custom lighting model requires Shader Graph Custom Function node (HLSL knowledge needed)
- Per-face noise shader is more expensive than standard PBR (acceptable for 2-4 entities)
- LOD mesh creation requires art pipeline work (3 mesh variants per entity)

### Risks
| Risk | Severity | Likelihood | Mitigation |
|------|----------|------------|------------|
| Custom lighting model breaks with URP updates | Low | Low | Pin URP version; test with each Unity update |
| Noise shader too expensive on low-end hardware | Low | Medium | LOD 1/2 use simplified shaders; noise only at LOD 0 |
| LOD cross-fade causes visual artifacts | Low | Medium | Test early; adjust fade width |

---

## Implementation Requirements

1. `WatcherBody` Shader Graph — custom lighting, rim light, emissive
2. `WatcherFace` Shader Graph — Perlin noise mask, eye glow points
3. `WatcherFreeze` Shader Graph — pulsing emissive overlay
4. LOD meshes — 3 variants per entity (100%, 50%, 25%)
5. `EntityRenderer` — material property updates driven by entity state

## References

- `design/gdd/entity-visuals.md` — Watcher model specs, shader parameters, LOD distances
