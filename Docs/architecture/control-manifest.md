# Control Manifest

> **Engine**: Unity 2022.3 LTS
> **Last Updated**: 2026-06-12
> **Manifest Version**: 2026-06-12
> **ADRs Covered**: ADR-0001 ~ ADR-0014 (all Accepted)
> **Status**: Active — regenerate with `/create-control-manifest` when ADRs change

This manifest is a programmer's quick-reference extracted from all Accepted ADRs,
technical preferences, and engine reference docs. For the reasoning behind each
rule, see the referenced ADR.

---

## Foundation Layer Rules

*Applies to: EventBus, SaveSystem, NetworkManager, AudioManager, scene management*

### Required Patterns

- **EventBus**: type-safe static class with `where T : struct` constraint — source: ADR-0001
- **EventBus**: `Subscribe<T>(handler, MonoBehaviour owner)` with AutoUnsubscriber for automatic cleanup — source: ADR-0001
- **EventBus**: cached snapshot (ToArray + version tracking) for zero-allocation Publish — source: ADR-0001
- **EventBus**: `[Conditional("DEBUG")] EnsureMainThread()` on all public methods — source: ADR-0014
- **EventBus**: FIFO ordering per event type — source: ADR-0014
- **EventBus**: `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` to clear static state on Play Mode entry — source: ADR-0014
- **EventBus**: try-catch per handler in Publish loop to prevent one bad handler blocking others — source: ADR-0001
- **Save System**: Newtonsoft.Json via `com.unity.nuget.newtonsoft-json` (not JsonUtility) — source: ADR-0002
- **Save System**: three-layer atomic write: `.tmp` → verify → `File.Replace` → `.bak` — source: ADR-0002
- **Save System**: version migration chain via `JObject`-level migration before deserialization — source: ADR-0002
- **Network**: NetworkManager facade — all PUN2 callbacks bridge to EventBus struct events — source: ADR-0003
- **Network**: `PhotonNetwork.AutomaticallySyncScene = false` in NetworkManager.Awake() — source: ADR-0006
- **Network**: Custom Properties use short keys (2-3 chars) for bandwidth efficiency — source: ADR-0013
- **Network**: Reconnection snapshot ~500 bytes JSON in Room Property 'snap' — source: ADR-0013
- **Audio**: AudioManager facade over FMOD with 8-bus hierarchy (Master/BGM/Ambience/SFX/SFX_3D/SFX_2D/UI/Voice) — source: ADR-0004
- **Audio**: TerrorDirector calls `IAudioManager.SetGlobalParameter` directly at 10Hz, NOT via EventBus — source: ADR-0004
- **Network Sync**: IPunObservable for realtime state, RPC for events, Custom Properties for persistent — source: ADR-0013
- **Network Sync**: entity sync at 10Hz, event sync on-change, persistent sync on-change — source: ADR-0013

### Forbidden Approaches

- **Never use string-based EventBus** (`EventBus.Subscribe("name", handler)`) — no compile-time safety, boxing GC pressure — source: ADR-0001
- **Never use C# events/delegates on systems** for cross-layer communication — violates layer dependency rules — source: ADR-0001
- **Never use UniRx** — over-engineering for simple pub/sub, unnecessary third-party dependency — source: ADR-0001
- **Never reference PUN2 directly from game systems** — always go through NetworkManager facade — source: ADR-0003
- **Never use JsonUtility for save data** — no Dictionary support, no NullValueHandling — source: ADR-0002
- **Never call EventBus from background threads** — Photon Voice 2 audio processing must NOT call EventBus — source: ADR-0014
- **Never use `File.WriteAllText` directly** — use atomic write pattern (.tmp → rename) — source: ADR-0002
- **Never let event structs exceed 32 bytes** — convention, pass references to pooled objects for large data — source: ADR-0001
- **Never use `string` fields in event structs** — use `int`/`enum` IDs to avoid heap allocation — source: ADR-0001
- **Never call `EventBus.ClearAll()` on station unload** — only on full game quit — source: ADR-0006

### Performance Guardrails

- **EventBus**: ~0.1ms/frame for 100 Publish calls — source: ADR-0014
- **Scene Loader**: <3s typical station load, ~1.5GB peak memory during overlap — source: ADR-0006
- **Network**: <50 KB/s total bandwidth, ~20 KB/s typical — source: ADR-0003
- **Entity Sync**: ~560 B/s typical (4 entities) — source: ADR-0007
- **Save System**: <100ms serialization for typical save file — source: ADR-0002

---

## Core Layer Rules

*Applies to: PlayerController, Entity AI, Multi-Scene architecture*

### Required Patterns

- **PlayerController**: CharacterController (not Rigidbody) — source: ADR-0005
- **PlayerController**: client-authoritative position (deliberate tradeoff: responsiveness > anti-cheat in co-op PvE) — source: ADR-0005
- **PlayerController**: manual gravity via `isGrounded` check — source: ADR-0005
- **PlayerController**: `Mathf.Min(Time.deltaTime, maxFrameTime)` to prevent tunneling on lag spikes — source: ADR-0005
- **PlayerController**: exponential smoothing `current = lerp(current, target, 1-e^(-speed*dt))` for camera — source: ADR-0005
- **Entities**: Host-only AI execution, clients receive sync data only — source: ADR-0007
- **Entities**: custom `IPunObservable` (NOT PhotonTransformView) — source: ADR-0007
- **Entities**: `InstantiateRoomObject` for entity spawning (room-owned, survives Host migration) — source: ADR-0007
- **Entities**: entity prefabs in `Assets/Resources/Prefabs/Entities/` (PUN2 requirement) — source: ADR-0007
- **Entities**: interpolation with `_previousPosition` + time-based `t = timeSinceSync / syncInterval` — source: ADR-0007
- **Scene**: three-scene architecture (Management persistent + SubwayCar + Station additive) — source: ADR-0006
- **Scene**: StationCleanupRegistry for non-MonoBehaviour subscriber cleanup — source: ADR-0006
- **Scene**: 6-phase station transition with overlap-frame safety protocol — source: ADR-0006

### Forbidden Approaches

- **Never attach PhotonTransformView to entity prefabs** — conflicts with IPunObservable — source: ADR-0007
- **Never run entity AI on clients** — Host-only — source: ADR-0007
- **Never use `PhotonNetwork.LoadLevel()`** — conflicts with Addressables — source: ADR-0006
- **Never call `PhotonNetwork.Destroy()` on clients** — only Host/MasterClient — source: ADR-0007
- **Never put persistent managers in station scenes** — station scenes MUST NOT contain GameManager, AudioManager, etc. — source: ADR-0006
- **Never use `LoadSceneMode.Single` for station loading** — use Addressables additive — source: ADR-0006
- **Never put entity prefabs in Addressables** — must be in Resources/ for InstantiateRoomObject — source: ADR-0007

### Performance Guardrails

- **Memory**: 500MB per single scene, ~1.5GB peak during overlap — source: ADR-0006
- **Entities**: 15K-22K triangles per entity, 88K max with 4 entities — source: ADR-0007
- **Gaze Detection**: 10Hz timer on Host, per-frame on clients for visual feedback — source: ADR-0007

---

## Feature Layer Rules

*Applies to: PostProcessing, DDA, RuleSystem, AnomalySystem*

### Required Patterns

- **PostProcessing**: single global Volume with code-driven parameters — source: ADR-0008
- **PostProcessing**: 11 effect channels (PostProcessChannel enum) — source: ADR-0008
- **PostProcessing**: max-value blending (not additive) to prevent oversaturation — source: ADR-0008
- **PostProcessing**: smoothstep `3t²-2t³` for transitions, per-channel independent timing — source: ADR-0008
- **PostProcessing**: dirty-flag optimization (~70% frames skip update) — source: ADR-0008
- **DDA**: modifier layer on base DifficultyConfig ScriptableObjects — source: ADR-0009
- **DDA**: exponential smoothing with factor 0.3 — source: ADR-0009
- **Rules**: fully data-driven via ScriptableObjects (StationRuleSet → RuleEntry → RuleCondition → RuleEffect) — source: ADR-0010
- **Rules**: per-player rule state (information asymmetry) — source: ADR-0010
- **Rules**: undiscovered rules are NEVER penalized — source: ADR-0010

### Forbidden Approaches

- **Never let DDA touch**: RuleCount, MaxContradictingRules, RuleComplexity, entity type unlocks — source: ADR-0009
- **Never apply additive post-processing blending** — use max-value to prevent oversaturation — source: ADR-0008

### Performance Guardrails

- **PostProcessing**: <2.0ms/frame total — source: ADR-0008
- **DDA**: ±15% max adjustment range — source: ADR-0009

---

## Presentation Layer Rules

*Applies to: UI, shaders, VFX, animations*

### Required Patterns

- **UI**: UI Toolkit for menus (retained mode, no 60fps pressure) — source: ADR-0011
- **UI**: UGUI for in-game HUD (CanvasRenderer, proven at 60fps) — source: ADR-0011
- **UI**: UGUI World Space Canvas for station signage — source: ADR-0011
- **Shaders**: custom URP Shader Graph per entity type — source: ADR-0012
- **LOD**: 3 levels (LOD0 <10m 100%, LOD1 10-25m 50%, LOD2 25-50m 25%, culled >50m) — source: ADR-0012
- **Entity Renderer**: material property updates driven by entity state — source: ADR-0012

### Forbidden Approaches

- **Never use UI Toolkit for in-game HUD** — retained mode causes unnecessary layout recalculations per frame — source: ADR-0011
- **Never use UI Toolkit World Space mode** — experimental in 2022.3, use UGUI World Space Canvas instead — source: ADR-0011

### Performance Guardrails

- **Entities**: 88K triangles max with 4 entities at LOD0 — source: ADR-0012

---

## Global Rules (All Layers)

### Naming Conventions

| Element | Convention | Example |
|---------|-----------|---------|
| Classes | PascalCase | `PlayerController` |
| Public fields/properties | PascalCase | `MoveSpeed` |
| Private fields | _camelCase | `_moveSpeed` |
| Methods | PascalCase | `TakeDamage()` |
| Files | PascalCase matching class | `PlayerController.cs` |
| Constants | PascalCase or UPPER_SNAKE_CASE | `MaxHP` / `MAX_HP` |
| Namespaces | PascalCase | `LastMetro.Player` |
| Event structs | PascalCase, ending in "Event" | `SanityChangedEvent` |

### Performance Budgets

| Target | Value |
|--------|-------|
| Framerate (recommended) | 60fps |
| Framerate (minimum) | 30fps |
| Frame budget | 16.6ms |
| Draw calls | 800 max |
| Visible triangles | 500K max |
| Memory | 2.2GB max |
| Real-time lights | 8 max |
| Network bandwidth | 50 KB/s max |

### Approved Libraries / Addons

- Photon PUN2 — multiplayer networking
- Photon Voice 2 — voice chat
- FMOD — dynamic audio engine
- Newtonsoft.Json — save serialization (via `com.unity.nuget.newtonsoft-json`)

### Forbidden APIs (Unity 2022.3 LTS)

No deprecated API file found at `docs/engine-reference/unity/deprecated-apis.md`.
All APIs used in ADRs are verified for Unity 2022.3 LTS.

### Cross-Cutting Constraints

- **Layer dependency**: PRESENTATION → FEATURE → CORE → FOUNDATION (never reverse)
- **Host authority**: all game state mutations happen on Host — source: ADR-0003
- **EventBus is primary communication**: systems never reference each other's concrete types — source: ADR-0001
- **ScriptableObjects for data**: all tuning data lives in SOs with default values — source: architecture.md
- **Composition over inheritance**: prefer component composition for entity behaviors — source: CLAUDE.md
