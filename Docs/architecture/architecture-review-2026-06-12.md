# Architecture Review Report

> **Date**: 2026-06-12
> **Engine**: Unity 2022.3 LTS + URP
> **GDDs Reviewed**: 35
> **ADRs Reviewed**: 0
> **Mode**: Full review

---

## Verdict: 🔴 FAIL

**Zero ADRs exist.** All 480+ technical requirements extracted from 35 GDDs are architectural gaps. No implementation can begin safely until foundational ADRs are written.

---

## Traceability Summary

| Status | Count | % |
|--------|-------|---|
| ✅ Covered | 0 | 0% |
| ⚠️ Partial | 0 | 0% |
| ❌ Gap | 483 | 100% |
| **Total requirements** | **483** | **100%** |

---

## Requirements by System (All Gaps)

### Layer 0 — Foundation (16 ADRs needed)

| System | GDD | TR Count | Critical Requirements |
|--------|-----|----------|----------------------|
| Game State Management | game-state-management.md | 22 | TR-STATE-001 (FSM architecture), TR-STATE-008 (GameManager singleton), TR-STATE-010 (EventBus safety), TR-STATE-018 (event ordering) |
| Player Controller | player-controller.md | 27 | TR-PC-001 (CharacterController vs Rigidbody), TR-PC-009 (camera smoothing math), TR-PC-018 (delta time clamping), TR-PC-021 (multiplayer sync) |
| Station Data | station-data.md | 26 | TR-SD-001 (ScriptableObject architecture), TR-SD-019 (StationDataManager singleton), TR-SD-002 (StationData schema) |
| Audio Management | audio-management.md | 15 | TR-AUDIO-001 (FMOD bus architecture), TR-AUDIO-008 (priority/eviction system), TR-AUDIO-012 (memory leak prevention) |
| Post-Processing | post-processing.md | 18 | TR-POST-001 (single global Volume), TR-POST-003 (effect source system), TR-POST-009 (<2ms budget), TR-POST-016 (singleton architecture) |

### Layer 1 — Core (9 ADRs needed)

| System | GDD | TR Count | Critical Requirements |
|--------|-----|----------|----------------------|
| Player State | player-state.md | 23 | TR-PS-001 (three-tier health), TR-PS-016 (Host-authoritative HP), TR-PS-003 (damage formula), TR-PS-010 (status effects) |
| Interaction System | interaction-system.md | 21 | TR-IS-002 (IInteractable interface), TR-IS-004 (priority formula), TR-IS-011 (multi-player lockout), TR-IS-012 (Host authority) |
| Inventory System | inventory-system.md | 21 | TR-INV-003 (ItemData SO schema), TR-INV-009 (Host-authoritative pickup), TR-INV-013 (struct vs class for GC) |
| Anomaly Switching | anomaly-switching.md | 24 | TR-AS-001 (AnomalyState enum), TR-AS-005 (Host-authoritative timer), TR-AS-002 (atomic full-station switch), TR-AS-012 (EventBus events) |
| Multiplayer Network | multiplayer-network.md | 36 | TR-MN-002 (Host-authoritative model), TR-MN-016 (<50 KB/s bandwidth), TR-MN-021 (host migration), TR-MN-025 (reconnection snapshot) |
| Lobby System | lobby-system.md | 30 | TR-LS-001 (Lobby state), TR-LS-013 (countdown→game start RPC), TR-LS-016 (brute-force protection) |
| Save System | save-system.md | 26 | TR-SV-006 (atomic save), TR-SV-008 (version migration), TR-SV-012 (SaveQueue serialization), TR-SV-021 (Steam Cloud sync) |
| Steam Integration | steam-integration.md | 15 | TR-STEAM-001 (SteamManager singleton), TR-STEAM-008 (cloud save async), TR-STEAM-014 (Steamworks.NET compatibility) |
| Station Generation | station-generation.md | 21 | TR-SG-001 (MVP pre-built scenes), TR-SG-008 (deterministic random), TR-SG-011 (load sequence), TR-SG-003 (SceneObjectRegistry) |

### Layer 2 — Feature (15 ADRs needed)

| System | GDD | TR Count | Critical Requirements |
|--------|-----|----------|----------------------|
| Anomaly Detection | anomaly-detection.md | 16 | TR-ANOMALY-001 (raycast detection), TR-ANOMALY-006 (LOCAL per client), TR-ANOMALY-003 (gaze progress math) |
| Rule Horror | rule-horror.md | 15 | TR-RULE-001 (RuleState tracking), TR-RULE-003 (effective rule selection), TR-RULE-006 (LOCAL cognitive state) |
| Sanity System | sanity-system.md | 15 | TR-SANITY-001 (Host-authoritative), TR-SANITY-002 (hysteresis tiers), TR-SANITY-004 (acceleration formula) |
| Entity System | entity-system.md | 18 | TR-ENTITY-001 (Host-authoritative AI), TR-ENTITY-002 (state machine), TR-ENTITY-003 (NavMeshAgent), TR-ENTITY-004 (<1KB/s sync) |
| Watcher Gaze | watcher-gaze.md | 16 | TR-GAZE-001 (three-layer detection), TR-GAZE-005 (Host-authoritative gaze), TR-GAZE-009 (performance budget) |
| Resource System | resource-system.md | 14 | TR-RESOURCE-001 (IItemEffect strategy pattern), TR-RESOURCE-007 (weighted random generation) |
| Puzzle System | puzzle-system.md | 12 | TR-PUZZLE-001 (three puzzle type configs), TR-PUZZLE-006 (Host puzzle locking), TR-PUZZLE-004 (brute-force protection) |
| Terror Director | terror-director.md | 14 | TR-TERROR-001 (tension model), TR-TERROR-006 (FMOD parameter output), TR-TERROR-010 (10Hz update) |
| Voice Proximity Chat | voice-proximity-chat.md | 17 | TR-VOICE-001 (Photon Voice 2), TR-VOICE-002 (distance attenuation), TR-VOICE-007 (sanity distortion) |
| Difficulty Manager | difficulty-manager.md | 16 | TR-DIFF-001 (5 DifficultyConfig SOs), TR-DIFF-003 (DDA ±15% bound), TR-DIFF-004 (exponential smoothing) |
| Run Flow | run-flow.md | 24 | TR-RUN-001 (RunState), TR-RUN-002 (6-phase state machine), TR-RUN-007 (host migration), TR-RUN-013 (11 event types) |
| Flashlight | flashlight.md | 20 | TR-FLASH-001 (Spot Light config), TR-FLASH-005 (battery drain formula), TR-FLASH-011 (network sync) |
| Readable Items | readable-items.md | 25 | TR-READABLE-001 (SO-driven content), TR-READABLE-002 (LOCAL read state), TR-READABLE-005 (dual content versions) |
| Ambient Narrative | ambient-narrative.md | 14 | TR-AMBIENT-001 (dual audio clips), TR-AMBIENT-004 (LOCAL whisper system), TR-AMBIENT-005 (whisper interval formula) |
| Entity Visuals | entity-visuals.md | 32 | TR-ENTITY-001 (watcher model specs), TR-ENTITY-004 (custom lighting shader), TR-ENTITY-003 (LOD strategy), TR-ENTITY-032 (<2ms render budget) |

### Layer 3 — Presentation (5 ADRs needed)

| System | GDD | TR Count | Critical Requirements |
|--------|-----|----------|----------------------|
| Player HUD | player-hud.md | 18 | TR-HUD-001 (UI Toolkit), TR-HUD-002 (Perlin noise fuzz), TR-HUD-008 (event subscriptions) |
| Team Status Panel | team-status-panel.md | 14 | TR-TEAM-008 (Photon CustomProperties sync), TR-TEAM-003 (larger fuzz than player HUD) |
| Menu System | menu-system.md | 19 | TR-MENU-001 (UI Toolkit), TR-MENU-006 (resolution rollback), TR-MENU-017 (responsive multi-aspect) |
| Rule Reading UI | rule-reading-ui.md | 20 | TR-RULEUI-002 (timeScale=0 pause), TR-RULEUI-003 (unscaledDeltaTime), TR-RULEUI-010 (TextMeshPro) |
| Signage UI | signage-ui.md | 20 | TR-SIGN-004 (world-space Canvas), TR-SIGN-008 (distortion types), TR-SIGN-005 (billboard Y-axis) |

---

## Blocking Issues (must resolve before PASS)

### 1. No Architecture Decisions Exist

Zero ADRs means:
- No agreed-upon data ownership model
- No defined EventBus contract
- No networking authority model documented
- No performance budgets allocated
- No interface contracts between systems

**Impact**: Any implementation started now risks rework when architectural decisions are made.

### 2. Foundation Layer Completely Uncovered

The 5 Foundation systems (Game State, Player Controller, Station Data, Audio Management, Post-Processing) have 104 combined requirements with zero coverage. These are prerequisites for ALL other systems.

### 3. Critical Cross-Cutting Concerns Undocumented

Multiple GDDs independently define:
- **EventBus pattern** (game-state, anomaly-switching, entity, sanity, interaction, inventory, run-flow, difficulty, readable-items, flashlight, HUD, menu — 12+ GDDs assume it)
- **Host-authoritative model** (player-state, anomaly-switching, entity, sanity, interaction, inventory, puzzle, resource, gaze, run-flow, flashlight — 11+ GDDs assume it)
- **ScriptableObject data architecture** (station-data, entity, voice, audio, gaze, difficulty, entity-visuals, signage — 8+ GDDs assume it)
- **FMOD integration** (audio, terror-director, anomaly-detection, entity, voice, ambient-narrative, readable-items, player-controller — 8+ GDDs assume it)
- **URP post-processing** (post-processing, sanity, anomaly-detection, player-state, flashlight, entity-visuals, terror-director — 7+ GDDs assume it)

These need ADRs to define the canonical implementation that all systems reference.

### 4. Engine Reference Docs Missing

No `docs/engine-reference/unity/modules/` directory exists. Key engine capabilities assumed by GDDs:
- URP Volume system (post-processing)
- CharacterController component (player movement)
- NavMesh/NavMeshAgent (entity pathfinding)
- Photon PUN2 integration patterns
- FMOD Unity integration patterns
- UI Toolkit (UXML/USS)
- Shader Graph (entity visuals)

---

## Cross-ADR Conflicts

**N/A** — No ADRs exist to conflict. However, the following **GDD-to-GDD implicit conflicts** were detected during requirement extraction:

### GDD Conflict 1: UI Framework Inconsistency
- `player-hud.md` TR-HUD-001: "HUD must be implemented using **UI Toolkit** with UXML structure"
- `inventory-system.md` TR-INV-015: "Slot UI uses **UGUI GridLayoutGroup**; selection animation uses DOTween"
- `rule-reading-ui.md` TR-RULEUI-001: "full-screen overlay **Canvas**"
- `signage-ui.md` TR-SIGN-004: "world-space **Canvas**"

**Impact**: Mixed UI Toolkit and UGUI usage. Need ADR to define when to use which framework.

### GDD Conflict 2: EventBus Implementation Ambiguity
- `game-state-management.md` TR-STATE-010: "EventBus must iterate subscriber list copies (ToArray())"
- `game-state-management.md` TR-STATE-018: "State transitions must publish three events in order: StateExited, StateChanged, StateEntered"
- Multiple GDDs reference `EventBus.Publish()` with different event data patterns (structs vs enums vs string keys)

**Impact**: No canonical EventBus implementation defined. Each system may implement differently.

### GDD Conflict 3: Singleton Proliferation
At least 8 systems assume singleton pattern:
- GameManager (TR-STATE-008)
- StationDataManager (TR-SD-019)
- AudioManager (TR-AUDIO-012)
- PostProcessingManager (TR-POST-016)
- SaveSystem (TR-SV-013)
- SteamManager (TR-STEAM-001)
- RunManager (TR-RUN-001, implied)
- DifficultyManager (TR-DIFF-001, implied)

**Impact**: Need ADR defining singleton lifecycle, initialization order, and inter-singleton dependencies.

### GDD Conflict 4: Time Scale Management
- `game-state-management.md` TR-STATE-011: "Paused state must set Time.timeScale = 0"
- `rule-reading-ui.md` TR-RULEUI-002: "Opening UI sets Time.timeScale = 0"
- `anomaly-switching.md` TR-AS-015: "Timer does NOT pause when game is paused"
- `terror-director.md` TR-TERROR-009: "timer freezes on pause"

**Impact**: Multiple systems independently manipulate timeScale. Need ADR for time scale authority.

---

## ADR Dependency Order (Recommended Implementation)

### Foundation (no dependencies) — Write First
1. **ADR-0001: Core Architecture** — GameManager singleton, initialization order, directory structure
2. **ADR-0002: Event Bus** — Canonical EventBus implementation, event naming, subscription patterns
3. **ADR-0003: ScriptableObject Data Architecture** — SO patterns, validation, default values
4. **ADR-0004: Game State Machine** — FSM implementation, state enum, transition rules
5. **ADR-0005: Input System** — Key bindings, mouse handling, input abstraction

### Core (depends on Foundation) — Write Second
6. **ADR-0006: Networking Architecture** — Host-authoritative model, Photon PUN2 patterns, RPC conventions
7. **ADR-0007: Player Controller** — CharacterController, movement, camera, multiplayer sync
8. **ADR-0008: FMOD Audio Architecture** — Bus layout, event conventions, 3D spatial, priority system
9. **ADR-0009: URP Post-Processing** — Volume management, effect source blending, performance budget
10. **ADR-0010: Station Data Schema** — StationData SO structure, validation, lookup patterns
11. **ADR-0011: Save System** — JSON persistence, atomic writes, version migration, Steam Cloud
12. **ADR-0012: UI Framework** — UI Toolkit vs UGUI decision, Canvas strategy, responsive design

### Feature (depends on Core) — Write Third
13. **ADR-0013: Anomaly State Machine** — AnomalyState enum, switching protocol, EventBus events
14. **ADR-0014: Entity AI Architecture** — State machine, NavMesh, Host authority, sync strategy
15. **ADR-0015: Sanity System** — Host-authoritative calculation, tier hysteresis, hallucination sync
16. **ADR-0016: Interaction System** — IInteractable interface, priority formula, multiplayer lockout
17. **ADR-0017: Inventory System** — ItemData schema, Host-authoritative pickup, struct slots
18. **ADR-0018: Station Generation** — MVP scene-based, deterministic random, load sequence
19. **ADR-0019: Rule Horror System** — RuleState tracking, verification logic, penalty execution
20. **ADR-0020: Resource System** — IItemEffect strategy, weighted random, item categories
21. **ADR-0021: Puzzle System** — Puzzle type configs, Host locking, difficulty scaling
22. **ADR-0022: Terror Director** — Tension model, FMOD parameter output, silence moments
23. **ADR-0023: Voice Proximity Chat** — Photon Voice 2, distance attenuation, sanity distortion
24. **ADR-0024: Difficulty Manager** — DDA bounds, exponential smoothing, config schema
25. **ADR-0025: Run Flow** — 6-phase state machine, countdown, victory/failure conditions
26. **ADR-0026: Anomaly Detection** — Raycast detection, gaze progress, LOCAL per client
27. **ADR-0027: Watcher Gaze** — Three-layer pipeline, Host-authoritative, performance budget

### Presentation (depends on Feature) — Write Last
28. **ADR-0028: Player HUD** — UI Toolkit implementation, sanity bar fuzz, event subscriptions
29. **ADR-0029: Menu System** — Settings persistence, resolution rollback, responsive layout
30. **ADR-0030: Readable Items** — SO-driven content, dual versions, LOCAL read state
31. **ADR-0031: Ambient Narrative** — Broadcast system, whisper system, FMOD integration
32. **ADR-0032: Entity Visuals** — Watcher model/shader, LOD, VFX budgets, animation state machine
33. **ADR-0033: Flashlight** — Spot Light, battery drain, network sync, post-processing coupling
34. **ADR-0034: Signage UI** — World-space Canvas, distortion effects, billboard rendering
35. **ADR-0035: Rule Reading UI** — Full-screen overlay, timeScale pause, unscaledDeltaTime

---

## Required ADRs (Prioritized)

### 🔴 Critical (Block MVP — Phase 1)

| Priority | ADR Title | Covers Systems | TR Count |
|----------|-----------|----------------|----------|
| 1 | Core Architecture | Game State, GameManager, initialization | 22 |
| 2 | Event Bus | All systems (cross-cutting) | ~15 |
| 3 | Game State Machine | State transitions, pause, loading | 22 |
| 4 | Networking Architecture | Multiplayer, Host authority, RPC | 36 |
| 5 | Player Controller | Movement, camera, stamina, sync | 27 |
| 6 | FMOD Audio Architecture | Audio bus, 3D spatial, priorities | 15 |
| 7 | URP Post-Processing | Volume management, effect blending | 18 |
| 8 | Station Data Schema | ScriptableObject architecture | 26 |
| 9 | Anomaly State Machine | Switching, events, timer | 24 |
| 10 | Entity AI Architecture | State machine, NavMesh, sync | 18 |
| 11 | Sanity System | Host-authoritative, tiers, hallucination | 15 |
| 12 | Interaction System | IInteractable, priority, lockout | 21 |
| 13 | UI Framework | UI Toolkit vs UGUI, Canvas strategy | ~10 |
| 14 | Input System | Key bindings, mouse, abstraction | ~15 |

### 🟡 Important (Phase 2-3)

| Priority | ADR Title | Covers Systems | TR Count |
|----------|-----------|----------------|----------|
| 15 | Inventory System | ItemData, pickup authority, slots | 21 |
| 16 | Station Generation | MVP scenes, deterministic random | 21 |
| 17 | Save System | JSON persistence, atomic writes | 26 |
| 18 | Rule Horror System | RuleState, verification, penalties | 15 |
| 19 | Resource System | IItemEffect, weighted random | 14 |
| 20 | Puzzle System | Puzzle configs, Host locking | 12 |
| 21 | Terror Director | Tension model, FMOD output | 14 |
| 22 | Voice Proximity Chat | Photon Voice 2, attenuation | 17 |
| 23 | Difficulty Manager | DDA, exponential smoothing | 16 |
| 24 | Run Flow | 6-phase state machine, countdown | 24 |
| 25 | Lobby System | Room management, ready state | 30 |
| 26 | Steam Integration | Achievements, cloud save | 15 |
| 27 | Anomaly Detection | Raycast, gaze progress | 16 |
| 28 | Watcher Gaze | Detection pipeline, performance | 16 |

### 🟢 Polish (Phase 3-4)

| Priority | ADR Title | Covers Systems | TR Count |
|----------|-----------|----------------|----------|
| 29 | Player HUD | UI Toolkit, sanity bar, events | 18 |
| 30 | Menu System | Settings, resolution, responsive | 19 |
| 31 | Readable Items | SO content, dual versions | 25 |
| 32 | Ambient Narrative | Broadcast, whisper, FMOD | 14 |
| 33 | Entity Visuals | Watcher model, shader, LOD, VFX | 32 |
| 34 | Flashlight | Spot Light, battery, sync | 20 |
| 35 | Signage UI | World Canvas, distortion | 20 |
| 36 | Rule Reading UI | Full-screen overlay, pause | 20 |
| 37 | Team Status Panel | Teammate sanity, Photon sync | 14 |

---

## Engine Compatibility Issues

### Engine Reference Docs Missing

No `docs/engine-reference/unity/` module docs exist. The following engine capabilities are assumed by GDDs but not verified against the pinned Unity 2022.3 LTS version:

| Capability | Assumed By | Risk |
|-----------|-----------|------|
| URP Volume system (code-driven parameter control) | post-processing, sanity, anomaly-detection, player-state, flashlight | LOW — well-documented API |
| CharacterController component | player-controller | LOW — stable API |
| NavMesh/NavMeshAgent | entity-system | LOW — stable API |
| Photon PUN2 integration | multiplayer-network, lobby, all multiplayer systems | LOW — mature plugin |
| FMOD Unity integration | audio-management, terror-director, all audio systems | LOW — mature plugin |
| UI Toolkit (UXML/USS) | player-hud, menu-system | MEDIUM — relatively new in 2022.3 |
| Shader Graph (URP) | entity-visuals, signage-ui | LOW — mature in URP |
| Photon Voice 2 | voice-proximity-chat | LOW — mature plugin |

### Recommended Action

Create `docs/engine-reference/unity/VERSION.md` (already exists) and add module docs for:
- URP Volume system API
- UI Toolkit patterns
- Photon PUN2 integration guide
- FMOD Unity integration guide

---

## Architecture Document Coverage

`docs/architecture/architecture.md` does **not exist**. No high-level architecture document defines:
- System layer diagram
- Data flow between systems
- API boundaries
- Initialization order
- Error handling strategy

---

## GDD Revision Flags

No ADRs exist to contradict GDD assumptions. However, the following GDD-to-GDD inconsistencies should be resolved:

| GDD | Issue | Action |
|-----|-------|--------|
| inventory-system.md | Uses UGUI (TR-INV-015) while player-hud.md uses UI Toolkit (TR-HUD-001) | Decide UI framework per context |
| anomaly-switching.md | Timer doesn't pause (TR-AS-015) but terror-director.md timer freezes on pause (TR-TERROR-009) | Clarify which timers pause |
| game-state-management.md | No Lobby state in enum (TR-STATE-002) but lobby-system.md requires it (TR-LS-001) | Add Lobby to GameState enum |

---

## Next Steps

### Immediate Actions (Top 3 ADRs)

1. **Write ADR-0001: Core Architecture** — This unblocks ALL other work. Define GameManager, initialization order, singleton lifecycle.
   ```
   /architecture-decision core-architecture
   ```

2. **Write ADR-0002: Event Bus** — 12+ GDDs assume this exists. Define the canonical implementation.
   ```
   /architecture-decision event-bus
   ```

3. **Write ADR-0006: Networking Architecture** — 11+ GDDs assume Host-authoritative. Define the model.
   ```
   /architecture-decision networking-architecture
   ```

### Pre-Gate Checklist

| Item | Status | Action |
|------|--------|--------|
| `docs/architecture/adr-*.md` | ❌ Missing | Write foundational ADRs |
| `docs/architecture/architecture.md` | ❌ Missing | Write after Foundation ADRs |
| `docs/engine-reference/unity/modules/` | ❌ Missing | Optional — add if API issues arise |
| `tests/unit/` | ❌ Missing | Run `/test-setup` |
| `tests/integration/` | ❌ Missing | Run `/test-setup` |
| `.github/workflows/tests.yml` | ❌ Missing | Run `/test-setup` |
| `design/accessibility-requirements.md` | ❌ Missing | Run `/ux-design` |
| `design/ux/interaction-patterns.md` | ❌ Missing | Run `/ux-design` |

---

*Re-run `/architecture-review` after each new ADR is written to verify coverage improves.*
