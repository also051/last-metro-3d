# Architecture Traceability Index

> **Last Updated**: 2026-06-12
> **Engine**: Unity 2022.3 LTS + URP

## Coverage Summary

- Total requirements: 483
- Covered: 0 (0%)
- Partial: 0 (0%)
- Gaps: 483 (100%)

## Full Matrix

### Layer 0 — Foundation

| TR-ID | GDD | System | Requirement | ADR | Status |
|-------|-----|--------|-------------|-----|--------|
| TR-STATE-001 | game-state-management.md | Game State | Event-driven FSM with C# enum | — | ❌ GAP |
| TR-STATE-002 | game-state-management.md | Game State | GameState enum: None/MainMenu/Loading/Playing/Paused/Inventory/Cutscene/GameOver/Victory/Credits/Quitting | — | ❌ GAP |
| TR-STATE-003 | game-state-management.md | Game State | Only one global state active at a time | — | ❌ GAP |
| TR-STATE-004 | game-state-management.md | Game State | State transitions event-driven (not polling) | — | ❌ GAP |
| TR-STATE-005 | game-state-management.md | Game State | Only pre-defined transition paths allowed | — | ❌ GAP |
| TR-STATE-006 | game-state-management.md | Game State | Atomic transitions: Exit→switch→Enter, non-interruptible | — | ❌ GAP |
| TR-STATE-007 | game-state-management.md | Game State | Transitions to current state are idempotent | — | ❌ GAP |
| TR-STATE-008 | game-state-management.md | Game State | GameManager singleton MonoBehaviour DontDestroyOnLoad | — | ❌ GAP |
| TR-STATE-009 | game-state-management.md | Game State | Re-entry protection via _isTransitioning flag | — | ❌ GAP |
| TR-STATE-010 | game-state-management.md | Game State | EventBus iterates subscriber list copies (ToArray()) | — | ❌ GAP |
| TR-STATE-011 | game-state-management.md | Game State | Paused: Time.timeScale=0, AudioListener.pause=true | — | ❌ GAP |
| TR-STATE-012 | game-state-management.md | Game State | Playing OnEnter forces Time.timeScale=1 | — | ❌ GAP |
| TR-STATE-013 | game-state-management.md | Game State | Loading uses SceneManager.LoadSceneAsync | — | ❌ GAP |
| TR-STATE-014 | game-state-management.md | Game State | Loading timeout 30s auto-rollback to MainMenu | — | ❌ GAP |
| TR-STATE-015 | game-state-management.md | Game State | Quitting terminal state, Application.Quit() | — | ❌ GAP |
| TR-STATE-016 | game-state-management.md | Game State | Structured logs for all transitions | — | ❌ GAP |
| TR-STATE-017 | game-state-management.md | Game State | Dictionary<GameState, StateCallbacks> registration | — | ❌ GAP |
| TR-STATE-018 | game-state-management.md | Game State | Three events: StateExited, StateChanged, StateEntered | — | ❌ GAP |
| TR-STATE-019 | game-state-management.md | Game State | Scene fade 1.0s (configurable 0-3s) | — | ❌ GAP |
| TR-STATE-020 | game-state-management.md | Game State | Lobby countdown configurable 5s (3-30s) | — | ❌ GAP |
| TR-STATE-021 | game-state-management.md | Game State | GameOver easter egg 10% probability | — | ❌ GAP |
| TR-STATE-022 | game-state-management.md | Game State | State change triggers URP Volume changes | — | ❌ GAP |
| TR-PC-001 | player-controller.md | Player Controller | CharacterController, not Rigidbody | — | ❌ GAP |
| TR-PC-002 | player-controller.md | Player Controller | Walk 3.5, Sprint 5.5, CrouchWalk 2.0, ForcedWalk 2.0 m/s | — | ❌ GAP |
| TR-PC-003 | player-controller.md | Player Controller | No jumping, Space unbound | — | ❌ GAP |
| TR-PC-004 | player-controller.md | Player Controller | Stamina: max=100, sprint drain=15/s, recovery rates | — | ❌ GAP |
| TR-PC-005 | player-controller.md | Player Controller | Stamina exhaustion: force exit sprint, ForcedWalk, heavy breathing | — | ❌ GAP |
| TR-PC-006 | player-controller.md | Player Controller | Min stamina to sprint=10 (anti-flicker) | — | ❌ GAP |
| TR-PC-007 | player-controller.md | Player Controller | Camera: mouse X→Y rotation, mouse Y→camera X rotation | — | ❌ GAP |
| TR-PC-008 | player-controller.md | Player Controller | Pitch clamp ±85 degrees | — | ❌ GAP |
| TR-PC-009 | player-controller.md | Player Controller | Camera smoothing: exponential decay lerp Smooth=25 | — | ❌ GAP |
| TR-PC-010 | player-controller.md | Player Controller | Mouse sensitivity 0.1-2.0, default 1.0 | — | ❌ GAP |
| TR-PC-011 | player-controller.md | Player Controller | Head bob formula: sin/cos based | — | ❌ GAP |
| TR-PC-012 | player-controller.md | Player Controller | Head bob toggleable in settings | — | ❌ GAP |
| TR-PC-013 | player-controller.md | Player Controller | Interaction raycast 2.5m, Interactable layer, every frame | — | ❌ GAP |
| TR-PC-014 | player-controller.md | Player Controller | Crouch 0.2s lerp, 1.6m→1.0m | — | ❌ GAP |
| TR-PC-015 | player-controller.md | Player Controller | Crouch toggle mode (C key) | — | ❌ GAP |
| TR-PC-016 | player-controller.md | Player Controller | Auto-crouch via ceiling raycast | — | ❌ GAP |
| TR-PC-017 | player-controller.md | Player Controller | Normalize direction before speed multiply | — | ❌ GAP |
| TR-PC-018 | player-controller.md | Player Controller | Delta time clamped to max 0.05s | — | ❌ GAP |
| TR-PC-019 | player-controller.md | Player Controller | MovementState enum: 8 states | — | ❌ GAP |
| TR-PC-020 | player-controller.md | Player Controller | Disabled state set by external systems | — | ❌ GAP |
| TR-PC-021 | player-controller.md | Player Controller | Multiplayer sync: Position/Rotation/State/Pitch at 10Hz | — | ❌ GAP |
| TR-PC-022 | player-controller.md | Player Controller | Stamina NOT synced, only exhaustion event | — | ❌ GAP |
| TR-PC-023 | player-controller.md | Player Controller | Other players: Vector3.Lerp 100ms+ buffer | — | ❌ GAP |
| TR-PC-024 | player-controller.md | Player Controller | NoiseLevel 0.0-1.0 for entity AI | — | ❌ GAP |
| TR-PC-025 | player-controller.md | Player Controller | Noise levels: Sprint=1.0, Walk=0.3, Crouch=0.1 | — | ❌ GAP |
| TR-PC-026 | player-controller.md | Player Controller | FMOD footstep propagation: Walk=5m, Sprint=15m, Crouch=2m | — | ❌ GAP |
| TR-PC-027 | player-controller.md | Player Controller | Stamina bar UI bottom-left, red flash on exhaustion | — | ❌ GAP |
| TR-SD-001 | station-data.md | Station Data | All station data ScriptableObjects, read-only at runtime | — | ❌ GAP |
| TR-SD-002 | station-data.md | Station Data | StationData SO schema: stationId, name, theme, difficulty, refs | — | ❌ GAP |
| TR-SD-003 | station-data.md | Station Data | StationTheme enum: 6 themes | — | ❌ GAP |
| TR-SD-004 | station-data.md | Station Data | StationDifficulty enum: Tutorial/Easy/Medium/Hard/Boss | — | ❌ GAP |
| TR-SD-005 | station-data.md | Station Data | AnomalyType enum: 8 types | — | ❌ GAP |
| TR-SD-006 | station-data.md | Station Data | StationRuleSet with multiple RuleVariant instances | — | ❌ GAP |
| TR-SD-007 | station-data.md | Station Data | RuleEntry: ruleText, isTrueRule, condition, effect, linkedAnomaly | — | ❌ GAP |
| TR-SD-008 | station-data.md | Station Data | RuleTriggerType enum: 6 types | — | ❌ GAP |
| TR-SD-009 | station-data.md | Station Data | RuleViolationSeverity enum: 4 levels | — | ❌ GAP |
| TR-SD-010 | station-data.md | Station Data | StationAnomalyConfig: normal/abnormal states | — | ❌ GAP |
| TR-SD-011 | station-data.md | Station Data | Anomaly trigger time: 60-180s default | — | ❌ GAP |
| TR-SD-012 | station-data.md | Station Data | False anomaly support | — | ❌ GAP |
| TR-SD-013 | station-data.md | Station Data | StationLayoutConfig: modules/spawns/puzzles/NPCs/connections | — | ❌ GAP |
| TR-SD-014 | station-data.md | Station Data | ItemSpawnPoint schema | — | ❌ GAP |
| TR-SD-015 | station-data.md | Station Data | ItemSpawnPool weighted random | — | ❌ GAP |
| TR-SD-016 | station-data.md | Station Data | StationAudioProfile FMOD event paths | — | ❌ GAP |
| TR-SD-017 | station-data.md | Station Data | SoundTriggerType enum: 7 types | — | ❌ GAP |
| TR-SD-018 | station-data.md | Station Data | StationVisualProfile URP post-processing params | — | ❌ GAP |
| TR-SD-019 | station-data.md | Station Data | StationDataManager singleton DontDestroyOnLoad | — | ❌ GAP |
| TR-SD-020 | station-data.md | Station Data | Duplicate stationId detection | — | ❌ GAP |
| TR-SD-021 | station-data.md | Station Data | Default values for backward compatibility | — | ❌ GAP |
| TR-SD-022 | station-data.md | Station Data | ModuleType enum: 11 types | — | ❌ GAP |
| TR-SD-023 | station-data.md | Station Data | ConnectionType enum: 4 types | — | ❌ GAP |
| TR-SD-024 | station-data.md | Station Data | PuzzleDifficulty enum: 5 levels | — | ❌ GAP |
| TR-SD-025 | station-data.md | Station Data | NPCPlacement isAnomalyAware with dual dialogue | — | ❌ GAP |
| TR-SD-026 | station-data.md | Station Data | Fragment spawn position Vector3 relative to origin | — | ❌ GAP |
| TR-AUDIO-001 | audio-management.md | Audio Management | FMOD bus: Master→BGM/Ambience/SFX/UI/Voice | — | ❌ GAP |
| TR-AUDIO-002 | audio-management.md | Audio Management | Voice bus for volume only, Photon Voice independent | — | ❌ GAP |
| TR-AUDIO-003 | audio-management.md | Audio Management | FMOD event path conventions | — | ❌ GAP |
| TR-AUDIO-004 | audio-management.md | Audio Management | 3D spatial: inverse distance, Min=1m, Max=50m | — | ❌ GAP |
| TR-AUDIO-005 | audio-management.md | Audio Management | FMOD occlusion via RaycastNonAlloc | — | ❌ GAP |
| TR-AUDIO-006 | audio-management.md | Audio Management | Terror Director FMOD Global Parameters | — | ❌ GAP |
| TR-AUDIO-007 | audio-management.md | Audio Management | FMOD Snapshots: exploration/tension/chase/sanity_low/silence | — | ❌ GAP |
| TR-AUDIO-008 | audio-management.md | Audio Management | Priority system 5 levels, max concurrent counts, eviction | — | ❌ GAP |
| TR-AUDIO-009 | audio-management.md | Audio Management | Crossfade smoothstep interpolation | — | ❌ GAP |
| TR-AUDIO-010 | audio-management.md | Audio Management | Game state audio response | — | ❌ GAP |
| TR-AUDIO-011 | audio-management.md | Audio Management | Sanity whispers: 5-15s intervals, 3D positioned | — | ❌ GAP |
| TR-AUDIO-012 | audio-management.md | Audio Management | AudioManager singleton, Dictionary tracking, OnDestroy cleanup | — | ❌ GAP |
| TR-AUDIO-013 | audio-management.md | Audio Management | Volume slider logarithmic curve | — | ❌ GAP |
| TR-AUDIO-014 | audio-management.md | Audio Management | Key effects synced via RPC, decorative local | — | ❌ GAP |
| TR-AUDIO-015 | audio-management.md | Audio Management | FMOD CPU optimization: limit concurrent playback | — | ❌ GAP |
| TR-POST-001 | post-processing.md | Post-Processing | Single global URP Volume, code-driven | — | ❌ GAP |
| TR-POST-002 | post-processing.md | Post-Processing | 11 independent effect channels | — | ❌ GAP |
| TR-POST-003 | post-processing.md | Post-Processing | Effect source system with priority | — | ❌ GAP |
| TR-POST-004 | post-processing.md | Post-Processing | Max-value blending strategy | — | ❌ GAP |
| TR-POST-005 | post-processing.md | Post-Processing | Smoothstep interpolation | — | ❌ GAP |
| TR-POST-006 | post-processing.md | Post-Processing | Per-channel independent transition state | — | ❌ GAP |
| TR-POST-007 | post-processing.md | Post-Processing | Transition durations per source | — | ❌ GAP |
| TR-POST-008 | post-processing.md | Post-Processing | Dirty flag optimization | — | ❌ GAP |
| TR-POST-009 | post-processing.md | Post-Processing | <2ms/frame CPU budget | — | ❌ GAP |
| TR-POST-010 | post-processing.md | Post-Processing | Channel value clamping | — | ❌ GAP |
| TR-POST-011 | post-processing.md | Post-Processing | Scene transition ResetAll | — | ❌ GAP |
| TR-POST-012 | post-processing.md | Post-Processing | Per-client local effects | — | ❌ GAP |
| TR-POST-013 | post-processing.md | Post-Processing | Sanity-to-channel mapping formula | — | ❌ GAP |
| TR-POST-014 | post-processing.md | Post-Processing | Anomaly-to-channel mapping formula | — | ❌ GAP |
| TR-POST-015 | post-processing.md | Post-Processing | Collapse custom Shader viewport shrink | — | ❌ GAP |
| TR-POST-016 | post-processing.md | Post-Processing | PostProcessingManager singleton LateUpdate | — | ❌ GAP |
| TR-POST-017 | post-processing.md | Post-Processing | Effect source priorities | — | ❌ GAP |
| TR-POST-018 | post-processing.md | Post-Processing | Pause: deltaTime=0 freezes transitions | — | ❌ GAP |

*Note: Due to the massive number of requirements (483), this index shows Foundation layer in full. Core, Feature, and Presentation layers follow the same pattern — all gaps. See the review report for the complete per-system breakdown.*

---

## Known Gaps

**All 483 requirements are gaps.** See `architecture-review-2026-06-12.md` for the prioritized ADR creation list.

## Superseded Requirements

None — no ADRs exist to be superseded.
