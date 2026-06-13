# ADR-0007: Host-Authoritative Entity AI Synchronization

## Status
Accepted

## Date
2026-06-12

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 2022.3 LTS |
| **Domain** | Entity AI / Multiplayer Sync |
| **Knowledge Risk** | LOW — NavMeshAgent and PUN2 sync are well-documented |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`, `design/gdd/entity-system.md`, `design/gdd/watcher-gaze.md` |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | Verify NavMeshAgent behavior when disabled on client; verify RoomObject ownership transfer on Host migration |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (EventBus — entity state events), ADR-0003 (NetworkManager — RPC bridge, Host authority), ADR-0005 (PlayerController — camera rotation sync for gaze), ADR-0006 (Multi-Scene — entity lifecycle tied to station scenes) |
| **Enables** | EntitySystem implementation, WatcherGaze implementation |
| **Updates** | ADR-0003 (entity sync section — IPunObservable replaces PhotonTransformView for entities) |
| **Blocks** | Entity AI implementation, Entity visual sync |
| **Ordering Note** | ADR-0001, ADR-0003, and ADR-0005 must be Accepted before this ADR |

## Context

末班地铁 has three entity types (Watcher, Mimic, Hunter) that threaten players in anomaly stations. The core design principle is **Host-Authoritative AI**: all entity decision-making (state machine, pathfinding, target selection, attack detection) runs exclusively on the Host. Clients receive synchronized position/rotation/state and render locally with interpolation.

The GDD (`entity-system.md`) defines:
- Entity state machine: Dormant → Spawning → Idle → Hunting ↔ Frozen → Attacking → Despawn
- Host runs AI, clients receive sync at 10Hz
- State changes via RPC, position via IPunObservable
- Bandwidth budget: < 1 KB/s typical (2 watchers)

The GDD (`watcher-gaze.md`) defines:
- Gaze detection uses three-layer filtering (distance → FOV cone → raycast)
- Host uses synced camera data for AI decisions
- Clients compute locally for visual feedback (screen effects)

This ADR defines how entity AI execution, state synchronization, and client-side rendering work together.

---

## Decision 1: AI Execution Model

**Entity AI runs ONLY on the Host. Clients do NOT run AI.**

```
Host Client                                     Other Clients
    │                                               │
    ├─ EntityManager.Update() runs                  │
    │  ├─ State machine transitions                 │
    │  ├─ NavMeshAgent.SetDestination()             │
    │  ├─ Target selection (every 2s)               │
    │  ├─ Attack detection (every frame)            │
    │  └─ Gaze detection (10Hz timer, for AI)       │
    │                                               │
    ├─ IPunObservable writes:                       ├─ IPunObservable reads:
    │  position, rotationY, state, targetId         │  position, rotationY, state, targetId
    │                                               │
    ├─ RPC on state change:                         ├─ RPC received:
    │  RPC_EntityStateChange(entityId, newState)    │  → update animation, VFX
    │                                               │
    └─ RPC on target change:                        └─ RPC received:
       RPC_EntityTargetChange(entityId, targetId)      → update prediction
```

**Why Host-only AI**:
- Prevents client-side cheating (entities can't be manipulated)
- Simplifies state reconciliation (single source of truth)
- Reduces client CPU (no NavMesh, no AI logic)
- Matches architecture.md Principle 1: Host-Authoritative Multiplayer

**Client-side entity components**:
- `EntityRenderer` — visual representation (model, materials, VFX)
- `EntityAnimator` — animation state machine (driven by synced state)
- `EntityAudioEmitter` — 3D audio (FMOD, driven by state)
- Clients do NOT have: `NavMeshAgent`, `EntityAI`, `EntityStateMachine`

**CRITICAL — Do NOT attach `PhotonTransformView` to entity prefabs.** `EntityBase` handles all serialization via `IPunObservable`. Attaching both causes double serialization and bandwidth waste. This overrides ADR-0003's bandwidth table reference to `PhotonTransformView` for entities — `EntityBase`'s custom `IPunObservable` is canonical.

---

## Decision 2: Entity State Synchronization

### 2.1 Position, Rotation, State, Target — IPunObservable at 10Hz

```csharp
// On EntityBase (attached to entity prefab, has PhotonView)
// Do NOT add PhotonTransformView — EntityBase handles all serialization
public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
{
    if (stream.IsWriting) // Host only
    {
        stream.SendNext(transform.position);
        stream.SendNext(transform.eulerAngles.y);
        stream.SendNext((int)_currentState);
        stream.SendNext(_currentTargetId); // -1 if no target
    }
    else // Clients
    {
        _networkPosition = (Vector3)stream.ReceiveNext();
        _networkRotationY = (float)stream.ReceiveNext();
        _networkState = (EntityState)(int)stream.ReceiveNext();
        _currentTargetId = (int)stream.ReceiveNext();

        // Record sync time for interpolation
        _lastSyncTime = Time.time;
        _previousPosition = transform.position;
    }
}
```

**Per-entity bandwidth**: position(12) + rotationY(4) + state(4) + targetId(4) + header(4) = **28 bytes** × 10Hz = **280 B/s per entity**.

### 2.2 Client-Side Interpolation

```csharp
if (!PhotonNetwork.IsMasterClient)
{
    float timeSinceSync = Time.time - _lastSyncTime;
    float syncInterval = 1f / 10f; // 10Hz = 0.1s
    float t = Mathf.Clamp01(timeSinceSync / syncInterval);

    // Lerp from position-at-sync-time to target
    transform.position = Vector3.Lerp(_previousPosition, _networkPosition, t);

    float rotLerp = Mathf.LerpAngle(
        transform.eulerAngles.y,
        _networkRotationY,
        t
    );
    transform.eulerAngles = new Vector3(0, rotLerp, 0);
}
```

**Why lerp, not extrapolation**: Entities change direction frequently (NavMesh pathfinding). Extrapolation causes overshoot when entities turn corners. Lerp with 10Hz updates provides smooth enough motion for horror pacing (entities move slowly, ~2.5 m/s).

### 2.3 State Changes — RPC Reliable

```csharp
// RPC names follow ADR-0003's NetworkRPCs constants pattern
[PunRPC]
private void RPC_EntityStateChange(int entityId, int newState)
{
    var oldState = _currentState;
    _currentState = (EntityState)newState;

    // Trigger animation
    _animator.SetInteger("State", newState);

    // Trigger VFX (e.g., Despawn dissolve)
    OnStateChanged?.Invoke(oldState, _currentState);

    // EventBus for other systems
    EventBus.Publish(new EntityEvents.StateChanged
    {
        EntityId = entityId,
        OldState = oldState,
        NewState = _currentState
    });
}
```

**Why RPC, not Custom Properties**: Entity state changes are infrequent (a few per entity lifetime) and need to trigger immediate reactions (animation transitions, VFX). Custom Properties would require polling. RPC Reliable ensures delivery.

### 2.4 Target Changes — RPC Reliable

```csharp
[PunRPC]
private void RPC_EntityTargetChange(int entityId, int targetPlayerId)
{
    _currentTargetId = targetPlayerId;
    // Used for client-side prediction (e.g., entity faces target direction)
}
```

### 2.5 Data NOT Synced

| Data | Why Not Synced |
|------|---------------|
| NavMesh path | Clients don't need path, only position |
| AI decision logic | Only Host runs AI |
| Gaze detection result | Clients compute locally for feedback |
| Spawn point selection | Host decides, clients see entity appear |
| Attack animation timing | Driven by state (Attacking state = play attack anim) |

---

## Decision 3: Entity Lifecycle and Ownership

### 3.1 Prefab Placement

Entity prefabs MUST be placed in `Assets/Resources/Prefabs/Entities/` for PUN2 compatibility. `PhotonNetwork.InstantiateRoomObject` loads from `Resources/`, not Addressables. This is a known deviation from the project's Addressables-first strategy, but PUN2 requires it.

### 3.2 Spawning (Host Only)

```csharp
// EntityManager (Host only)
public void SpawnEntity(EntityType type, Vector3 position)
{
    // Instantiate via PhotonNetwork (Host owns all entities)
    var go = PhotonNetwork.InstantiateRoomObject(
        $"Prefabs/Entities/{type}",
        position,
        Quaternion.identity
    );

    var entity = go.GetComponent<EntityBase>();
    entity.Initialize(_nextEntityId++, _config.GetConfig(type));
    _activeEntities.Add(entity);

    // Notify all clients
    EventBus.Publish(new EntityEvents.EntitySpawned
    {
        EntityId = entity.EntityId,
        Type = type,
        Position = position
    });
}
```

**`PhotonNetwork.InstantiateRoomObject`** (not `Instantiate`): Room objects are owned by the room, not a specific player. When the Host disconnects, room objects transfer to the new Host — entity AI continues seamlessly.

### 3.3 Despawning (Host Only)

```csharp
public void DespawnEntity(int entityId)
{
    if (!PhotonNetwork.IsMasterClient) return; // Guard: only Host can destroy room objects

    var entity = _activeEntities.Find(e => e.EntityId == entityId);
    if (entity == null) return;

    _activeEntities.Remove(entity);
    PhotonNetwork.Destroy(entity.gameObject);

    EventBus.Publish(new EntityEvents.EntityDespawned
    {
        EntityId = entityId
    });
}

public void DespawnAll()
{
    if (!PhotonNetwork.IsMasterClient) return;
    foreach (var entity in _activeEntities.ToArray())
        DespawnEntity(entity.EntityId);
}
```

### 3.4 Station Scene Lifecycle

Entities are tied to station scenes (ADR-0006):
- `StationEvents.TransitionBegin` → `EntityManager.DespawnAll()` (before overlap)
- `StationEvents.TransitionComplete` → entity spawning can begin (after new station loaded)
- Entities are `InstantiateRoomObject` — they survive Host transfer but NOT scene unload

**EventBus cleanup**: `EntityManager` is a MonoBehaviour in the Management scene (persistent). Its EventBus subscriptions (e.g., `AnomalyEvents.SwitchComplete`, `StationEvents.TransitionBegin`) survive station transitions. Station-scoped subscriptions (per-station spawn point registrations) use `StationCleanupRegistry` (ADR-0006) and are cleaned up in `StationGenerator.UnloadStation()`.

---

## Decision 4: NavMesh on Host vs Clients

**Host**: Entities have `NavMeshAgent` components. AI drives `SetDestination()`, `speed`, `isStopped`.

**Clients**: Entities do NOT have `NavMeshAgent`. They receive interpolated positions via `IPunObservable` and render at those positions. No pathfinding needed.

**Implementation**: Entity prefab has a `NavMeshAgent` component, but it is disabled on clients:

```csharp
// In EntityBase.Awake()
if (!PhotonNetwork.IsMasterClient)
{
    var agent = GetComponent<NavMeshAgent>();
    if (agent != null) agent.enabled = false;
}
```

**Why not disable via prefab variant**: Keeping the same prefab for Host and clients simplifies management. The `NavMeshAgent` is lightweight when disabled (no pathfinding computation).

**Frozen state on Host**: When entity is Frozen (being watched), `NavMeshAgent.isStopped = true` but `destination` is NOT cleared. When unfrozen, pathfinding resumes toward the same target without recalculation.

---

## Decision 5: Host Migration and Entity State

When the Host disconnects, PUN2 promotes a new Host. Entity AI must survive this transition.

**RoomObject advantage**: Entities spawned via `PhotonNetwork.InstantiateRoomObject` are owned by the room, not the player. They survive Host disconnect and transfer to the new Host.

### 5.1 Entity ID Management

Entity IDs must be globally unique across Host migrations. The `_nextEntityId` counter is synced via Room Custom Properties:

```csharp
// In SpawnEntity (Host only):
entity.Initialize(_nextEntityId++, _config.GetConfig(type));
// Persist to Room Properties so new Host picks up the counter
PhotonNetwork.CurrentRoom.SetCustomProperties(
    new ExitGames.Client.PythonHashtable { { "eid", _nextEntityId } }
);
```

On becoming Host, read the counter:
```csharp
_nextEntityId = (int)PhotonNetwork.CurrentRoom.CustomProperties["eid"];
```

### 5.2 Host Migration Flow

The new Host subscribes to `NetworkHostMigratedEvent` (from ADR-0003) via EventBus:

```csharp
// In EntityManager.OnEnable()
EventBus.Subscribe<NetworkHostMigratedEvent>(OnHostMigrated);
```

```csharp
private void OnHostMigrated(NetworkHostMigratedEvent evt)
{
    StartCoroutine(BecomeHostAfterStabilization());
}

private IEnumerator BecomeHostAfterStabilization()
{
    // Wait for ADR-0003's stabilization period (5s)
    // During this window, no AI runs — entities are inert
    yield return new WaitForSeconds(5f);

    // Discover all existing entities in the scene
    _activeEntities.Clear();
    _activeEntities.AddRange(FindObjectsOfType<EntityBase>());

    // Read synced entity ID counter
    if (PhotonNetwork.CurrentRoom.CustomProperties.ContainsKey("eid"))
        _nextEntityId = (int)PhotonNetwork.CurrentRoom.CustomProperties["eid"];

    foreach (var entity in _activeEntities)
    {
        var agent = entity.GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            agent.enabled = true;

            // Validate position is on NavMesh
            if (!agent.isOnNavMesh)
            {
                NavMesh.SamplePosition(entity.transform.position, out var hit, 5f, NavMesh.AllAreas);
                agent.Warp(hit.position);
            }
        }

        // ResumeAI: reconstruct state from last synced data
        entity.ResumeAI();
    }
}
```

### 5.3 ResumeAI Contract

`ResumeAI()` reconstructs the entity's AI state from the last synced `IPunObservable` data:

```csharp
public void ResumeAI()
{
    // State: already synced via IPunObservable (_networkState)
    _currentState = _networkState;

    // Target: already synced via IPunObservable (_currentTargetId)
    if (_currentTargetId >= 0)
    {
        var targetPlayer = FindPlayerById(_currentTargetId);
        if (targetPlayer != null)
        {
            var agent = GetComponent<NavMeshAgent>();
            if (agent != null && agent.enabled)
                agent.SetDestination(targetPlayer.transform.position);
        }
    }

    // Timers: reset to safe defaults (no stale timer state)
    _stateTimer = 0f;

    // If entity was mid-attack, force Despawn (attack timer lost, safer to reset)
    if (_currentState == EntityState.Attacking)
        TransitionTo(EntityState.Despawn);
}
```

**Edge case — entity mid-attack**: If Host disconnects during an entity's attack animation (0.5s), the new Host forces the entity to Despawn state. This is safer than resuming an attack with a lost timer. The attacked player's death state is already synced (player state is Host-authoritative via ADR-0003).

### 5.4 Stabilization Period

During the 5s stabilization period (from ADR-0003), entity AI is completely inert. Entities remain visible at their last synced position but do not move or attack. This prevents entities from acting on stale player positions during the migration window.

---

## Decision 6: Gaze Detection Integration

### 6.1 Host-Side Gaze (for AI) — 10Hz Timer

The Host runs gaze detection on a 10Hz timer (matching camera sync rate) to drive entity AI:

```csharp
// In EntityManager
private float _gazeTimer;
private const float GazeInterval = 1f / 10f; // 10Hz

private void Update()
{
    if (!PhotonNetwork.IsMasterClient) return;

    // AI tick (every frame for smooth movement)
    UpdateEntityAI(Time.deltaTime);

    // Gaze detection (10Hz — matches camera sync rate)
    _gazeTimer += Time.deltaTime;
    if (_gazeTimer >= GazeInterval)
    {
        _gazeTimer -= GazeInterval;
        UpdateGazeDetection();
    }
}

private void UpdateGazeDetection()
{
    foreach (var watcher in _watchers)
    {
        bool isWatched = false;
        foreach (var player in _allPlayers)
        {
            // Player camera data available at 10Hz via ADR-0005 IPunObservable
            // (position + camera rotation synced in player's OnPhotonSerializeView)
            if (GazeDetection.IsPlayerWatchingEntity(player, watcher))
            {
                isWatched = true;
                break;
            }
        }

        if (isWatched && watcher.CurrentState == EntityState.Hunting)
            watcher.TransitionTo(EntityState.Frozen);
        else if (!isWatched && watcher.CurrentState == EntityState.Frozen)
            watcher.TransitionTo(EntityState.Hunting);
    }
}
```

**Camera data**: Player camera rotation (yaw + pitch) is synced as part of the player's `IPunObservable` (ADR-0005, 10Hz). The Host aggregates this into queryable camera forward vectors for each player.

### 6.2 Client-Side Gaze (for Visual Feedback)

Each client computes its OWN gaze state for immediate visual feedback (screen edge glow, audio cue):

```csharp
// LocalPlayerGaze (each client, for feedback only)
void Update()
{
    if (PhotonNetwork.IsMasterClient) return; // Host uses AI gaze

    foreach (var watcher in _localWatchers)
    {
        bool amWatching = GazeDetection.IsPlayerWatchingEntity(_localPlayer, watcher);
        watcher.SetLocalGazeFeedback(amWatching); // Screen edge effect
    }
}
```

**Why local gaze on clients**: The 10Hz camera sync introduces ~100ms latency. If clients waited for Host gaze results, the screen feedback would feel laggy. Local computation gives instant feedback.

**Consistency**: Host gaze result is authoritative (drives Frozen/Hunting). Client gaze is approximate (drives visual feedback only). Discrepancies are invisible to players because the entity state sync from Host overrides client predictions within 100ms.

**Known player-facing behavior**: During the ~100ms window, a client may show "gaze established" visual feedback while the entity is still Hunting on the Host. If the entity attacks during this window, the player perceives "I was watching it but it attacked me." This is a documented design trade-off, not a bug — QA should be aware.

---

## Decision 7: Entity Collision

Entities use a trigger collider for attack detection, NOT physics collision with players:

```
Layer "Entity" → entity colliders
Layer "Player" → player colliders
Layer Matrix:
  Entity × Player → Ignore (no physics push)
  Entity × Entity → Ignore
  Entity × Default → Collide (walls, floor)
```

**Attack detection**: Uses distance check (`Vector3.Distance`), not trigger overlap. The entity's trigger collider is used only for NavMesh obstacle avoidance, not for attack hit detection.

---

## Decision 8: Performance Budget

| Metric | Typical (2 Watchers) | Worst-Case (4 Entities) | Notes |
|--------|---------------------|--------------------------|-------|
| Entity bandwidth | 560 B/s | 1120 B/s | 28 bytes × 10Hz × entity count |
| State RPC frequency | < 5/entity/min | < 5/entity/min | Infrequent state changes |
| Host AI CPU | < 0.5ms/frame | < 1.0ms/frame | State machine + target eval + gaze |
| Client entity CPU | < 0.1ms/frame | < 0.2ms/frame | Interpolation only, no AI |
| Max concurrent entities | 2 (MVP) | 4 (Phase 3) | Configurable via EntityConfig |

**Budget note**: The typical MVP case (2 watchers) is well under 1 KB/s. The worst-case (4 entities) reaches ~1.12 KB/s, which is still negligible within the architecture's 50 KB/s total bandwidth budget.

---

## Consequences

### Positive
- Single source of truth for entity state — no reconciliation needed
- Clients are lightweight (no AI, no NavMesh)
- RoomObjects survive Host migration seamlessly
- Local gaze computation provides instant feedback despite network latency
- Bandwidth negligible (560 B/s typical, 1.12 KB/s worst-case)

### Negative
- Host has higher CPU load (runs all AI)
- 10Hz sync creates ~100ms entity position latency for clients
- Host migration causes 5s AI pause (stabilization period)
- Entity prefabs must be in Resources folder (PUN2 requirement, not Addressables)
- Clients cannot predict entity movement (lerp only, no extrapolation)

### Risks
| Risk | Severity | Likelihood | Mitigation |
|------|----------|------------|------------|
| Host migration leaves entity in undefined state | High | Low (rare) | ResumeAI contract: reconstruct from IPunObservable; force Despawn if mid-attack |
| Host CPU overload with many entities | Medium | Low (max 4) | Profile early; cap concurrent entities |
| Entity position snap on Host migration | Low | Rare | 5s stabilization + lerp smooths transition |
| Gaze "lie" window (client shows feedback, entity still Hunting) | Low | Expected | 100ms window; documented design trade-off |
| Entity prefab path drift from Addressables pattern | Low | Medium | Documented: Resources folder is PUN2 requirement |

---

## Known Player-Facing Behaviors (for QA)

| Behavior | Cause | Acceptable? |
|----------|-------|-------------|
| Entity snaps position on Host migration | New Host reconstructs from last synced position | Yes — Host migration is rare, horror masks it |
| "I was watching it but it attacked me" | Client gaze feedback is local (~100ms ahead of Host) | Yes — documented design trade-off |
| Entity freezes for 5s after Host migration | Stabilization period prevents stale AI | Yes — UI should show "reconnecting..." |
| Entity disappears on Host migration mid-attack | Forced Despawn to prevent stuck state | Yes — entity respawns after cooldown |

---

## Implementation Requirements

1. `EntityBase` — abstract MonoBehaviour with PhotonView, IPunObservable (custom, NOT PhotonTransformView), state machine
2. `EntityManager` — Host-only manager: spawn, despawn, AI update loop, gaze 10Hz timer
3. `WatcherAI` — concrete AI for Watcher: state machine, target selection, NavMesh control
4. `GazeDetection` — three-layer gaze filter: distance → FOV → raycast
5. `EntityRenderer` — client-side: interpolation, animation, VFX
6. Entity prefabs in `Assets/Resources/Prefabs/Entities/` (PUN2 requirement)
7. Entity prefab: PhotonView + EntityBase (NO PhotonTransformView)

## References

- `design/gdd/entity-system.md` — Entity types, state machine, sync model, formulas
- `design/gdd/watcher-gaze.md` — Gaze detection algorithm, three-layer filtering
- `docs/architecture/adr-0003-photon-pun2-integration.md` — RPC bridge, Host authority, migration flow
- `docs/architecture/adr-0005-player-movement.md` — Player camera rotation sync (for gaze)
- `docs/architecture/adr-0006-multi-scene-architecture.md` — Entity lifecycle tied to station scenes
