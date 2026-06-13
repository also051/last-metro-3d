# ADR-0013: Network Synchronization Strategy

## Status
Accepted

## Date
2026-06-12

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 2022.3 LTS |
| **Domain** | Multiplayer Networking |
| **Knowledge Risk** | LOW — PUN2 sync patterns are well-documented |
| **References Consulted** | `design/gdd/multiplayer-network.md`, `docs/architecture/adr-0003-photon-pun2-integration.md` |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | Verify Custom Properties size limits for reconnection snapshot; verify RPC Reliable delivery guarantees |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0003 (NetworkManager — RPC bridge, Custom Properties schema) |
| **Enables** | All multiplayer systems |
| **Blocks** | Network sync implementation for all game state |
| **Ordering Note** | ADR-0003 must be Accepted before this ADR |

## Context

末班地铁 synchronizes multiple types of game state across 4 players. Different data types have different requirements for frequency, reliability, and authority. This ADR defines the synchronization strategy for each data type, building on ADR-0003's NetworkManager facade and RPC bridge.

The GDD (`multiplayer-network.md`) defines:
- Host-authoritative model
- Bandwidth budget: < 50 KB/s total (including voice)
- 10Hz position sync
- Custom Properties for persistent state
- RPC for event-driven state changes

---

## Decision 1: Sync Method per Data Type

| Data | Method | Frequency | Reliability | Authority | Rationale |
|------|--------|-----------|-------------|-----------|-----------|
| Player position/rotation | IPunObservable | 10Hz | Unreliable | Client (self) | ADR-0005: client-authoritative for responsive controls |
| Player camera rotation | IPunObservable | 10Hz | Unreliable | Client (self) | Needed for Host-side gaze detection |
| Entity position/rotation/state | IPunObservable | 10Hz | Unreliable | Host | ADR-0007: Host-only AI |
| Entity state changes | RPC | On change | Reliable | Host | Immediate animation/VFX trigger |
| Game state (GameState) | Custom Properties | On change | Reliable | Host | Persistent, queryable by late joiners |
| Anomaly state | RPC | On switch | Reliable | Host | One-time event per station |
| Room properties (station, phase) | Custom Properties | On change | Reliable | Host | Persistent, late-join accessible |
| Player properties (sanity, alive) | Custom Properties | On change | Reliable | Host | Host writes for all players |
| Rule violations | EventBus → RPC | On event | Reliable | Host | All players need to know |
| Voice chat | Photon Voice 2 | Continuous | Unreliable | Local | Separate stream, 3D spatial |
| Countdown timer | Custom Properties | 1Hz | Reliable | Host | Synchronized across all clients |
| Interaction state | RPC | On event | Reliable | Client → Host | Request-confirm pattern |

---

## Decision 2: Custom Properties Schema

### Room Properties (shared, Host writes)

| Key | Type | Description |
|-----|------|-------------|
| `gs` | int | GameState enum value |
| `as` | AnomalyState | Current anomaly state |
| `sid` | string | Current station ID |
| `si` | int | Station index (0-4) |
| `ct` | float | Countdown timer (synced at 1Hz) |
| `rp` | int | Run phase |
| `eid` | int | Next entity ID counter |
| `tp` | string | Scene transition phase |

### Player Properties (Host writes for ALL players)

| Key | Type | Description |
|-----|------|-------------|
| `hp` | float | Current HP (0-100) |
| `sn` | float | Current sanity (0-100) |
| `al` | bool | Is alive |
| `inv` | int[] | Inventory slot item IDs |
| `il` | bool | Is loaded (scene transition) |
| `lf` | bool | Load failed (scene transition) |

**Short keys**: All keys are 2-3 characters for bandwidth efficiency. Custom Properties are transmitted as a complete dictionary on every update — shorter keys = less bandwidth.

---

## Decision 3: Sync Frequency Tiers

| Tier | Frequency | Data | Budget |
|------|-----------|------|--------|
| **Realtime** | 10Hz | Position, rotation, camera | ~3.2 KB/s (4 players + entities) |
| **Event** | On change | State transitions, RPCs | ~0.5 KB/s (burst) |
| **Persistent** | On change | Custom Properties | ~0.2 KB/s (burst) |
| **Voice** | Continuous | Photon Voice 2 | ~16 KB/s |
| **Total** | — | — | **~20 KB/s** (within 50 KB/s budget) |

---

## Decision 4: Reconnection Snapshot

When a player reconnects, they need a full game state snapshot. This is stored in Room Custom Properties (always accessible):

```csharp
// Snapshot structure (stored as JSON string in Room Property "snap")
public class ReconnectionSnapshot
{
    public string StationId;
    public int StationIndex;
    public AnomalyState AnomalyState;
    public float CountdownTimer;
    public EntityState[] EntityStates;       // All active entities
    public Vector3[] EntityPositions;
    public PlayerSnapshot[] Players;         // All players' state
    public float GameTime;
}

public class PlayerSnapshot
{
    public int ActorId;
    public float HP;
    public float Sanity;
    public bool IsAlive;
    public Vector3 Position;
    public int[] Inventory;
}
```

**Snapshot update timing**: Host updates the snapshot:
- On station transition completion
- On anomaly state change
- On player death/respawn
- Every 30 seconds (periodic safety net)

**Snapshot size**: ~500 bytes (JSON). Well within Custom Properties limit.

---

## Decision 5: Latency Compensation

| Scenario | Compensation | Notes |
|----------|-------------|-------|
| Player position | None (client-authoritative) | ADR-0005: responsive controls > anti-cheat |
| Entity position | Lerp interpolation | ADR-0007: 10Hz lerp, no extrapolation |
| Interaction | Host confirmation | Client predicts locally, Host confirms/rolls back |
| Rule violation | Immediate (Host-decided) | No prediction — violation is Host-authoritative |
| Game state transitions | None | State changes are discrete events, not continuous |

---

## Decision 6: Host Migration State Transfer

When the Host disconnects, the new Host inherits:
1. All Room Custom Properties (game state, station, anomaly)
2. All RoomObjects (entities — ADR-0007)
3. All Player Properties (sanity, HP, inventory)

**What is NOT transferred** (lost on migration):
- Active RPCs in transit
- Entity AI internal timers (reconstructed via ResumeAI — ADR-0007)
- Pending EventBus events

**Stabilization period**: 5 seconds (from ADR-0003). During this window:
- No game state mutations
- Entity AI paused
- All clients sync to new Host's state

---

## Consequences

### Positive
- Clear data-type → sync-method mapping — no ambiguity
- Short Custom Property keys minimize bandwidth
- Reconnection snapshot enables seamless rejoin
- Bandwidth budget is realistic (~20 KB/s, well under 50 KB/s)
- Host migration preserves all critical state

### Negative
- Client-authoritative position enables speed hacking (acceptable for co-op PvE)
- Custom Properties have size limits (reconnection snapshot must be compact)
- Host migration loses in-flight RPCs (edge case, rare)

### Risks
| Risk | Severity | Likelihood | Mitigation |
|------|----------|------------|------------|
| Custom Properties size limit hit | Medium | Low | Snapshot is ~500 bytes; limit is ~32 KB |
| RPC Reliable delivery delay | Low | Low | PUN2 handles retransmission; no custom retry needed |
| Host migration loses entity timers | Low | Rare | ADR-0007: ResumeAI reconstructs from synced state |

---

## Implementation Requirements

1. `NetworkManager` — Custom Properties read/write, RPC bridge (ADR-0003)
2. `ReconnectionSnapshot` — snapshot struct, serialization
3. `PropertySyncManager` — periodic Custom Properties updates
4. `HostMigrationHandler` — snapshot update + stabilization flow

## References

- `design/gdd/multiplayer-network.md` — Full GDD with bandwidth calculations, reconnection flow
- `docs/architecture/adr-0003-photon-pun2-integration.md` — NetworkManager facade, RPC bridge
- `docs/architecture/adr-0005-player-movement.md` — Client-authoritative position
- `docs/architecture/adr-0007-entity-ai-sync.md` — Host-authoritative entity sync
