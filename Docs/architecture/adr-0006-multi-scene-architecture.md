# ADR-0006: Multi-Scene Architecture with Addressables

## Status
Accepted

## Date
2026-06-12

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 2022.3 LTS |
| **Domain** | Scene Management |
| **Knowledge Risk** | LOW — Addressables and additive scene loading are well-documented |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`, `design/gdd/station-generation.md` |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | Verify Addressables package version compatibility with Unity 2022.3 LTS |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (EventBus — scene lifecycle events, AutoUnsubscriber), ADR-0003 (NetworkManager — persistent scene residency, RoomProperties) |
| **Enables** | StationGeneration, RunFlow, LoadingScreen, Memory management |
| **Blocks** | StationGenerator implementation, LoadingScreen implementation |
| **Ordering Note** | ADR-0001 must be Accepted before this ADR (scene lifecycle events use EventBus) |

## Context

末班地铁 uses a multi-scene architecture where gameplay spans multiple Unity scenes loaded additively. The game needs:

1. **Persistent management objects** (GameManager, AudioManager, NetworkManager, SaveSystem, EventBus) that survive scene transitions
2. **SubwayCar scene** — the train interior where players spawn and travel between stations
3. **Station scenes** — individual subway stations loaded/unloaded per visit

Unity's default `SceneManager.LoadScene` destroys all objects on scene unload, which would kill persistent managers. Additive scene loading solves this, and **Addressables** provides async loading with memory management (reference counting, automatic unloading).

The GDD (`station-generation.md`) defines the station loading lifecycle. **Note**: The GDD specifies "unload current first, then load new" but the ADR reorders this to "load new first, then unload old" (the overlap-frame approach) to prevent a frame where no station geometry exists. The GDD should be updated to match.

---

## Decision 1: Scene Hierarchy

**Three-scene architecture**: one persistent management scene + two gameplay scenes loaded additively.

```
┌─────────────────────────────────────────────────────────┐
│  Management Scene (Persistent, Never Unloaded)          │
│  ├─ GameManager                                         │
│  ├─ AudioManager (FMOD)                                 │
│  ├─ NetworkManager (Photon PUN2)                        │
│  ├─ SaveSystem                                          │
│  ├─ EventBus (static, lives here logically)             │
│  ├─ RunManager                                          │
│  ├─ DifficultyManager                                   │
│  ├─ SpawnManager                                        │
│  └─ LoadingScreen (UI overlay)                          │
├─────────────────────────────────────────────────────────┤
│  SubwayCar Scene (Additive, Loaded During Gameplay)     │
│  ├─ Train Interior Geometry + NavMesh                   │
│  ├─ Player Spawn Points                                 │
│  ├─ Train Doors (trigger station arrival)               │
│  └─ SubwayCar-specific AudioEmitters                    │
├─────────────────────────────────────────────────────────┤
│  Station Scene (Additive, Swapped Per Station Visit)    │
│  ├─ Station Geometry + NavMesh (pre-baked for MVP)      │
│  ├─ Item Spawn Points (dynamic objects instantiated)    │
│  ├─ Puzzle Placements                                   │
│  ├─ NPC Placements                                      │
│  ├─ Exit Instances                                      │
│  ├─ Rule Signage Placements                             │
│  └─ Station AudioEmitters (FMOD)                        │
└─────────────────────────────────────────────────────────┘
```

**Management scene** is loaded first via `SceneManager.LoadScene("Management", LoadSceneMode.Single)` at boot. It is never unloaded during gameplay. All persistent managers reside here.

**SubwayCar scene** is loaded once when gameplay starts (after menu) and persists throughout the run. Players spawn inside the train. The train scene is unloaded only when returning to menu.

**Station scene** is swapped each station visit via Addressables.

### Station Scene Contract

Every station scene MUST contain:
- Root tagged `"StationRoot"` (for identification during overlap)
- Pre-baked NavMesh surface (MVP)
- Player spawn points (4 indexed positions)
- At least one exit

Every station scene MUST NOT contain:
- Persistent managers (GameManager, AudioManager, etc.)
- EventBus static references
- `DontDestroyOnLoad` objects

---

## Decision 2: Addressables Key Convention

**Custom short keys** (not asset paths) for all Addressable scenes:

| Scene | Addressable Key | Group |
|-------|----------------|-------|
| Management | `Management` | Management |
| SubwayCar | `SubwayCar` | SubwayCar |
| Station_EchoAlley | `Station_EchoAlley` | Stations_MVP |
| Station_Forgotten | `Station_Forgotten` | Stations_MVP |

Keys are assigned manually in the Addressable Editor. Convention: `{SceneName}` (no path prefix). Station keys follow pattern `Station_{Id}` where `{Id}` matches `StationData.stationId` from the ScriptableObject.

**Validation**: Before loading, call `Addressables.GetResourceLocationsAsync(key)` to verify the key exists. If result is empty, log error and fall back (see Decision 5 error handling).

**Scene groups**:

| Group | Content | Load Behavior |
|-------|---------|---------------|
| `Management` | Management scene | Load once at boot, never unload |
| `SubwayCar` | SubwayCar scene | Load at run start, unload at run end |
| `Stations_MVP` | All MVP station scenes | Load/unload per station visit |

Labels: `station` (all station scenes), `mvp` / `phase3` (phase filtering).

---

## Decision 3: Photon PUN2 Scene Synchronization

> **CRITICAL**: `PhotonNetwork.AutomaticallySyncScene` must be set to `false`.

PUN2's default `AutomaticallySyncScene = true` forces all clients to load the same scene as the Master Client via `PhotonNetwork.LoadLevel()`. This directly conflicts with Addressables-based additive scene loading. If not disabled, PUN2 will fight the Addressables loader.

```csharp
// In NetworkManager.Awake() or initialization
PhotonNetwork.AutomaticallySyncScene = false;
```

**Manual scene sync protocol**:

1. **Host** decides next station (via RunManager)
2. **Host** writes station key to Room Custom Properties: `RoomProperties.CurrentStation = "Station_EchoAlley"`
3. **All clients** (including host) receive `OnRoomPropertiesUpdate`, read the station key
4. **All clients** load the station scene via Addressables additively
5. **Each client** sets `PlayerProperty.IsLoaded = true` when scene load completes
6. **Host** polls PlayerProperties — when all 4 players have `IsLoaded = true`, host proceeds with `StationGenerator.LoadStation()` and dynamic object spawning
7. **Host** sets `RoomProperties.TransitionPhase = "Complete"` to signal all clients

**Timeout**: If any client hasn't set `IsLoaded = true` within **30 seconds**, host logs warning and proceeds anyway (the client will see a partially loaded scene). If a client fails completely, host can kick via `NetworkManager.KickPlayer()`.

**Failure handling**: If a client's Addressables load fails, it sets `PlayerProperty.LoadFailed = true`. Host detects this and either retries (once) or kicks the player.

---

## Decision 4: Scene Loading Lifecycle

### 4.1 Boot Sequence

```
Application.Start
    │
    ├─ 1. SceneManager.LoadScene("Management", Single)
    │      └─ GameManager, AudioManager, NetworkManager, SaveSystem initialize
    ├─ 2. NetworkManager sets PhotonNetwork.AutomaticallySyncScene = false
    ├─ 3. SaveSystem.LoadAsync() — load settings + progression
    ├─ 4. Menu logic (in Management scene)
    └─ 5. Wait for player to start run
```

### 4.2 Run Start (Entering Gameplay)

```
Player clicks "Start Run"
    │
    ├─ 1. LoadingScreen.Show("boarding...")
    │      └─ Wait for fade-to-black (fully opaque BEFORE proceeding)
    ├─ 2. Addressables.LoadSceneAsync("SubwayCar", Additive)
    │      └─ await loadHandle.Task
    ├─ 3. NetworkManager.JoinOrCreateRoom()
    ├─ 4. RunManager.BeginRun()
    └─ 5. LoadingScreen.Hide()
```

### 4.3 Station Transition (Arriving at New Station) — FULL SEQUENCE

```
RunManager decides next station
    │
    ├─ PHASE 1: PREPARE
    │  ├─ 1. LoadingScreen.Show(stationName)
    │  │      └─ await fade-to-black (LoadingScreen MUST be fully opaque before proceeding)
    │  ├─ 2. EventBus.Publish(new StationEvents.TransitionBegin { ... })
    │  │      └─ EntitySystem pauses all entity AI
    │  │      └─ TerrorDirector pauses audio updates
    │  │      └─ SaveSystem saves checkpoint
    │  └─ 3. Host writes station key to Room Custom Properties
    │         └─ All clients receive OnRoomPropertiesUpdate
    │
    ├─ PHASE 2: CLEANUP OLD STATION (before overlap)
    │  ├─ 4. StationGenerator.UnloadStation() — manual cleanup
    │  │      ├─ Clear SceneObjectRegistry (items, puzzles, NPCs, exits)
    │  │      ├─ Unsubscribe station-scoped EventBus handlers (non-MonoBehaviour)
    │  │      ├─ StationCleanupRegistry.UnsubscribeAll()
    │  │      └─ Null out all station-scoped references
    │  ├─ 5. Disable all Renderer components on old station root
    │  │      └─ Prevents double-rendering during overlap (LoadingScreen covers this anyway)
    │  ├─ 6. Mute old station FMOD audio emitters
    │  │      └─ EventBus.Publish(new StationEvents.AudioCleanup { })
    │  └─ 7. Set old station URP Volume weight to 0
    │
    ├─ PHASE 3: LOAD NEW STATION (overlap begins)
    │  ├─ 8. All clients: var loadHandle = Addressables.LoadSceneAsync(nextStationKey, Additive)
    │  │      └─ await loadHandle.Task — MUST complete before proceeding
    │  ├─ 9. Each client sets PlayerProperty.IsLoaded = true
    │  └─ 10. Host waits for all players' IsLoaded == true (30s timeout)
    │
    ├─ PHASE 4: INITIALIZE NEW STATION
    │  ├─ 11. StationGenerator.LoadStation(stationData)
    │  │      ├─ SpawnItems(layoutConfig.itemSpawnPoints)
    │  │      ├─ SpawnPuzzles(layoutConfig.puzzlePlacements)
    │  │      ├─ SpawnNPCs(layoutConfig.npcPlacements)
    │  │      └─ SpawnExits(layoutConfig.connections)
    │  └─ 12. StationGenerator registers station-scoped EventBus subscriptions
    │         └─ Non-MonoBehaviour subscriptions tracked in StationCleanupRegistry
    │
    ├─ PHASE 5: UNLOAD OLD STATION (overlap ends)
    │  ├─ 13. All clients: var unloadHandle = Addressables.UnloadSceneAsync(oldStationHandle)
    │  │      └─ await unloadHandle.Task — MUST complete before proceeding
    │  └─ 14. Verify unload: check handle.Status == AsyncOperationStatus.Succeeded
    │         └─ On failure: log error (do NOT call Resources.UnloadUnusedAssets during gameplay)
    │
    ├─ PHASE 6: FINALIZE
    │  ├─ 15. Teleport players to new station spawn points (see Decision 7)
    │  ├─ 16. EventBus.Publish(new StationEvents.TransitionComplete { ... })
    │  │      └─ EntitySystem resumes entity AI
    │  │      └─ TerrorDirector resumes audio updates
    │  └─ 17. LoadingScreen.Hide()
```

**Key ordering rules**:
- LoadingScreen MUST be fully opaque before Phase 2 begins (prevents visual artifacts)
- Old station cleanup (Phase 2) MUST complete before new station starts receiving events (Phase 4)
- New station load (Phase 8) MUST await completion before spawning objects (Phase 11)
- Old station unload (Phase 13) MUST await completion before TransitionComplete (Phase 16)
- Player teleport (Phase 15) happens AFTER old station unload to avoid physics conflicts

### 4.4 Return to Menu (Run End)

```
Player returns to menu (death, quit, or victory)
    │
    ├─ 1. EventBus.Publish(new RunEvents.RunEnd { ... })
    ├─ 2. EventBus.ClearAll() — full clear (returning to menu, safe to reset all)
    ├─ 3. Addressables.UnloadSceneAsync(stationHandle) — await
    ├─ 4. Addressables.UnloadSceneAsync(subwayCarHandle) — await
    ├─ 5. Resources.UnloadUnusedAssets() — safe here (non-gameplay state)
    ├─ 6. SaveSystem.SaveAsync() — persist run results
    └─ 7. Show menu (in Management scene)
```

---

## Decision 5: Error Handling and Recovery

### Scene Load Failure

```csharp
private async Task<SceneInstance> LoadStationWithRetry(string stationKey, int maxRetries = 1)
{
    for (int attempt = 0; attempt <= maxRetries; attempt++)
    {
        try
        {
            var handle = Addressables.LoadSceneAsync(stationKey, LoadSceneMode.Additive);
            await handle.Task;

            if (handle.Status == AsyncOperationStatus.Succeeded)
                return handle.Result;

            Debug.LogError($"[SceneLoader] Load failed (attempt {attempt + 1}): {handle.OperationException}");
            Addressables.Release(handle);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SceneLoader] Load exception (attempt {attempt + 1}): {ex.Message}");
        }

        if (attempt < maxRetries)
            await Task.Delay(1000); // 1s between retries
    }

    // All retries exhausted — publish failure event, return to menu
    EventBus.Publish(new StationEvents.LoadFailed { StationKey = stationKey });
    throw new StationLoadException($"Failed to load station '{stationKey}' after {maxRetries + 1} attempts");
}
```

**Recovery flow**:
1. Retry once (1s delay)
2. If still failed: publish `StationEvents.LoadFailed` → UI shows error
3. Return to Management scene (menu) — do NOT leave players in broken state
4. The old station remains loaded during retry attempts (only unload after new station confirmed loaded)

### Scene Unload Failure

If `Addressables.UnloadSceneAsync` fails:
- Log error with `handle.OperationException`
- Do NOT call `Resources.UnloadUnusedAssets()` during gameplay (too expensive, causes frame spike)
- Accept the leak for this session — the leaked scene will be cleaned up on return to menu
- On return to menu: call `Resources.UnloadUnusedAssets()` as final cleanup

---

## Decision 6: EventBus and Station-Scoped Cleanup

**EventBus.ClearAll() is called ONLY on return to menu or application exit.** It is NOT called on station scene unload.

**Rationale**: The Management scene's subscribers (GameManager, AudioManager, NetworkManager) must survive station transitions. Clearing EventBus on station unload would destroy persistent subscriptions.

### Cleanup Layers

| Layer | Mechanism | When Triggered |
|-------|-----------|----------------|
| MonoBehaviour subscribers | `AutoUnsubscriber.OnDestroy()` | Unity destroys GO on scene unload |
| Non-MonoBehaviour subscribers | `StationCleanupRegistry.UnsubscribeAll()` | Explicit call in `StationGenerator.UnloadStation()` (Phase 2) |
| Station-scoped references | `StationGenerator.UnloadStation()` nulls all refs | Explicit call before Addressables unload |

### StationCleanupRegistry

```csharp
/// <summary>
/// Tracks non-MonoBehaviour EventBus subscriptions for a station scene.
/// StationGenerator calls UnsubscribeAll() BEFORE Addressables unload.
/// </summary>
public class StationCleanupRegistry
{
    private readonly List<Action> _unsubscribeActions = new List<Action>();

    public void TrackSubscription(Action unsubscribeAction)
    {
        _unsubscribeActions.Add(unsubscribeAction);
    }

    public void UnsubscribeAll()
    {
        foreach (var unsub in _unsubscribeActions)
            unsub.Invoke();
        _unsubscribeActions.Clear();
    }
}
```

**Pattern**: All non-MonoBehaviour station-scoped subscribers must register their unsubscribe action with `StationCleanupRegistry` during subscription:

```csharp
// Example: subscribing from a non-MonoBehaviour
var unsub = EventBus.Subscribe<AnomalyEvents.SwitchComplete>(OnAnomalySwitch);
_stationCleanupRegistry.TrackSubscription(unsub);
```

**Rule**: If a subscriber is a MonoBehaviour, use `AutoUnsubscriber`. If it's a plain C# class, register with `StationCleanupRegistry`. Both are cleaned up in Phase 2 (before overlap begins).

---

## Decision 7: Player Positioning During Scene Transitions

`SpawnManager` in the Management scene handles player positioning. It maintains a **registered list** of player references (not `FindObjectsOfType`):

```csharp
public class SpawnManager : MonoBehaviour
{
    private readonly List<PlayerController> _registeredPlayers = new List<PlayerController>();

    // Called by PlayerController on spawn
    public void RegisterPlayer(PlayerController player) => _registeredPlayers.Add(player);
    public void UnregisterPlayer(PlayerController player) => _registeredPlayers.Remove(player);

    public void TeleportPlayersToStation(StationSpawnPoints spawnPoints)
    {
        for (int i = 0; i < _registeredPlayers.Count; i++)
        {
            var spawnPoint = spawnPoints.GetSpawnPoint(i % spawnPoints.Count);
            _registeredPlayers[i].TeleportTo(spawnPoint.position, spawnPoint.rotation);
        }
    }
}
```

**Spawn point ordering**: Spawn points are indexed 0–3, matching Photon actor numbers (modulo 4).

**Teleport safety**:
```csharp
public void TeleportTo(Vector3 position, Quaternion rotation)
{
    // Validate spawn point is not inside geometry
    if (Physics.CheckCapsule(position + Vector3.up * 0.1f, position + Vector3.up * (_characterController.height - 0.1f), _characterController.radius))
    {
        Debug.LogWarning($"[Teleport] Spawn point {position} is inside geometry — using fallback offset");
        position += Vector3.up * 1.5f; // Lift above ground
    }

    _characterController.enabled = false;
    transform.position = position;
    transform.rotation = rotation;
    _characterController.enabled = true;
}
```

**Teleport timing**: Players are teleported AFTER the old station is unloaded (Phase 15) to avoid physics conflicts with old-station colliders.

---

## Decision 8: Overlap-Frame Safety Protocol

During the brief overlap (Phases 3–5), both old and new station scenes are loaded. The following mitigations prevent visual and gameplay artifacts:

| System | Mitigation | When |
|--------|-----------|------|
| **Rendering** | Disable all `Renderer` components on old station root | Phase 2, step 5 |
| **Physics** | Players stay in SubwayCar until old station unloaded | Phase 6, step 15 |
| **Audio** | Mute old station FMOD emitters | Phase 2, step 6 |
| **Post-Processing** | Set old station URP Volume weight to 0 | Phase 2, step 7 |
| **Entity AI** | Pause all entities via TransitionBegin event | Phase 1, step 2 |
| **Lighting** | Old station's real-time lights disabled with Renderers | Phase 2, step 5 |

**Lightmap memory**: Both stations' lightmaps are loaded during overlap. With baked lighting, each station uses ~200–300MB lightmap data. Peak memory during overlap: ~1GB (both lightmaps) + ~500MB (other assets). Total ~1.5GB, within the 2.2GB budget.

**Single-scene memory budget**: 500MB per station scene (normal operation). The 2.2GB total budget accommodates the overlap peak.

---

## Decision 9: NavMesh Handling

**Each scene has its own pre-baked NavMesh (MVP).**

| Scene | NavMesh Content |
|-------|----------------|
| SubwayCar | Train interior navigation |
| Station | Station interior navigation |

**Key constraints**:
- NavMesh surfaces are per-scene — agents CANNOT pathfind across scene boundaries
- Players are teleported between scenes (SubwayCar ↔ Station), not walked across
- Entity AI operates within a single scene only — entities never cross scene boundaries
- During overlap, two NavMeshes coexist — entity AI is paused (Phase 1) to prevent agents from recalculation onto the new NavMesh

**Phase 3**: Runtime NavMesh baking for procedural stations will use `NavMeshSurface.BuildNavMesh()` after module assembly. This is addressed in the Phase 3 expansion, not in this ADR.

---

## Decision 10: FMOD Audio Lifecycle

**FMOD event instances are NOT automatically tied to Unity scenes.** They persist until explicitly stopped.

**Rule**: All station-scoped FMOD events must be stopped when the station is unloaded.

```
StationEvents.TransitionBegin → AudioManager stops station ambient/events
StationEvents.TransitionComplete → AudioManager starts new station ambient/events
```

**StudioListener**: Attached to the local player (in SubwayCar/Station scene), NOT to a persistent object. This ensures 3D audio positioning is correct relative to the player.

**AudioManager** (Management scene) manages FMOD lifecycle via EventBus:
- `TransitionBegin` → stop old station audio, fade out
- `TransitionComplete` → start new station audio, fade in

---

## Consequences

### Positive
- Persistent managers survive scene transitions — no `DontDestroyOnLoad` spaghetti
- Clean memory management via Addressables reference counting
- Station scenes can be developed independently (separate Unity scenes)
- LoadingScreen overlay always available in Management scene
- EventBus.ClearAll() only on menu return — persistent subscribers safe
- Photon scene sync handled explicitly — no PUN2 conflicts

### Negative
- Overlap frame during station transition (mitigated by rendering/audio/physics disabling)
- Addressables adds build complexity (groups, labels, build pipeline)
- Station-scoped cleanup requires discipline (AutoUnsubscriber + StationCleanupRegistry)
- Photon coordination adds latency to station transitions (all clients must report loaded)

### Risks
| Risk | Severity | Likelihood | Mitigation |
|------|----------|------------|------------|
| AutoUnsubscriber race with manual cleanup | High | Medium | Explicit ordering: Phase 2 cleanup before Phase 4 init |
| NavMesh disconnect between SubwayCar and Station | Medium | High (MVP) | Players teleported, never walked across boundary |
| Double memory during overlap exceeds budget | Medium | Medium | Disable old station rendering; 1.5GB peak within 2.2GB |
| EventBus handler leak for non-MonoBehaviour subscribers | Medium | Medium | StationCleanupRegistry pattern enforced |
| Photon client load-time variance | Medium | Medium | 30s timeout, host waits for all clients |
| Addressables key typo | Low | Medium | Validation via GetResourceLocationsAsync before load |

---

## Implementation Requirements

1. `SceneLoader` — Addressables wrapper with retry, timeout, progress, and error events
2. `LoadingScreen` — UI overlay in Management scene (must fade to fully opaque before scene swap)
3. `SpawnManager` — registered player list, teleport with physics validation
4. `StationCleanupRegistry` — tracks non-MonoBehaviour EventBus subscriptions per station
5. `NetworkManager` — `AutomaticallySyncScene = false`, manual scene sync via RoomProperties
6. Station scenes registered in Addressable groups with custom short keys

## References

- `design/gdd/station-generation.md` — Station loading lifecycle, SceneObjectRegistry
- `docs/architecture/architecture.md` — Principle 4 (Multi-Scene Architecture)
- Unity Addressables documentation
- Photon PUN2 — `AutomaticallySyncScene` documentation
