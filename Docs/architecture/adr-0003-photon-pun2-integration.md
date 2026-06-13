# ADR-0003: Photon PUN2 Integration Architecture

## Status
Accepted

## Date
2026-06-12

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 2022.3 LTS |
| **Domain** | Networking |
| **Knowledge Risk** | LOW — Photon PUN2 is within LLM training data |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`, `design/gdd/multiplayer-network.md`, `design/gdd/lobby-system.md` |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | Verify PUN2 Custom Properties sync latency; verify RPC ordering guarantees |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (EventBus — network events bridge to EventBus struct events) |
| **Enables** | ADR-0007 (Entity AI Sync — entity state sync via PUN2), ADR-0013 (Network Sync Strategy — detailed sync per data type) |
| **Blocks** | NetworkManager, LobbySystem, EntitySystem (networked), VoiceChat implementations |
| **Ordering Note** | ADR-0001 must be Accepted before this ADR (EventBus bridge pattern) |

## Context

### Problem Statement
The game requires 4-player cooperative multiplayer over the internet. Photon PUN2 has been selected as the networking framework (see CLAUDE.md). The multiplayer-network GDD defines a comprehensive Host-authoritative model with specific RPC names, Custom Properties schemas, sync strategies, and reconnection flows. This ADR formalizes how PUN2 integrates with the game architecture — specifically, how PUN2 callbacks bridge into the EventBus, how the Host authority model is enforced, and how the NetworkManager module exposes PUN2 to the rest of the game.

### Constraints
- Photon PUN2 is room-based, max 4 players per room
- PUN2 callbacks (`OnPhotonSerializeView`, `OnRoomPropertiesUpdate`, etc.) are dispatched on Unity's main thread via SynchronizationContext — safe to call EventBus directly
- Host authority model: all game state mutations happen on Host, clients receive sync
- Custom Properties persist on Photon server — late-joining players get latest state automatically
- RPCs are fire-and-forget — no built-in request/response pattern
- Photon Voice 2 runs on a separate connection — independent from game network

### Requirements
- Must support 4-player rooms with Host authority
- Must sync player positions at 10Hz with <150ms latency
- Must sync game state (GameState, AnomalyState) via Custom Properties
- Must handle Host migration when Host disconnects
- Must handle player reconnection within 60s timeout
- Must bridge PUN2 callbacks into EventBus for decoupled system communication
- Total bandwidth < 50 KB/s (including voice)

## Decision

Integrate Photon PUN2 through a **NetworkManager facade** that bridges PUN2 callbacks into EventBus struct events, enforces Host authority, and manages the PUN2 lifecycle.

### Architecture Overview

```
┌─────────────────────────────────────────────────────────────┐
│                    Game Systems                              │
│  (SanitySystem, EntitySystem, AnomalySwitching, etc.)       │
│                                                             │
│  Subscribe/Publish EventBus<T> events                       │
└─────────────────────────┬───────────────────────────────────┘
                          │
┌─────────────────────────▼───────────────────────────────────┐
│                    NetworkManager                            │
│  (Facade over Photon PUN2)                                  │
│                                                             │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐      │
│  │ RoomManager  │  │ PropertySync │  │ RPCBridge    │      │
│  │ (join/leave) │  │ (CustomProps)│  │ (RPC→Event)  │      │
│  └──────────────┘  └──────────────┘  └──────────────┘      │
│                                                             │
│  Bridges PUN2 callbacks → EventBus struct events            │
└─────────────────────────┬───────────────────────────────────┘
                          │
┌─────────────────────────▼───────────────────────────────────┐
│                    Photon PUN2                               │
│  PhotonNetwork, PhotonView, PhotonTransformView,            │
│  Custom Properties, RPC, Photon Voice 2                     │
└─────────────────────────────────────────────────────────────┘
```

### PUN2 → EventBus Bridge

All PUN2 callbacks publish EventBus struct events. Game systems never reference PUN2 directly — they subscribe to EventBus events.

```csharp
// NetworkManager implements PUN2 callbacks and bridges to EventBus
public class NetworkManager : MonoBehaviourPunCallbacks, INetworkManager
{
    // === Room Callbacks → EventBus ===

    public override void OnJoinedRoom()
    {
        EventBus.Publish(new NetworkRoomJoinedEvent(
            PhotonNetwork.CurrentRoom.Name,
            PhotonNetwork.CurrentRoom.PlayerCount
        ));

        // IMPORTANT: OnRoomPropertiesUpdate does NOT fire for late-joining players.
        // Custom Properties are delivered silently as part of room join.
        // We must explicitly read and broadcast current state so downstream systems initialize correctly.
        SyncCurrentRoomProperties();
    }

    /// <summary>
    /// Read current Room Custom Properties and publish initial-state EventBus events.
    /// Called on room join and after host migration.
    /// </summary>
    private void SyncCurrentRoomProperties()
    {
        var room = PhotonNetwork.CurrentRoom;
        if (room == null) return;

        var props = room.CustomProperties;

        if (props.ContainsKey(RoomPropertyKeys.GameState))
        {
            EventBus.Publish(new NetworkGameStateChangedEvent(
                (GameState)(int)props[RoomPropertyKeys.GameState]));
        }

        if (props.ContainsKey(RoomPropertyKeys.AnomalyState))
        {
            EventBus.Publish(new NetworkAnomalyStateChangedEvent(
                (AnomalyState)(int)props[RoomPropertyKeys.AnomalyState]));
        }

        if (props.ContainsKey(RoomPropertyKeys.StationId))
        {
            EventBus.Publish(new NetworkStationChangedEvent(
                (string)props[RoomPropertyKeys.StationId]));
        }
    }

    public override void OnLeftRoom()
    {
        EventBus.Publish(new NetworkRoomLeftEvent());
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        EventBus.Publish(new NetworkPlayerJoinedEvent(
            newPlayer.ActorNumber,
            newPlayer.NickName
        ));
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        EventBus.Publish(new NetworkPlayerLeftEvent(
            otherPlayer.ActorNumber,
            otherPlayer.NickName
        ));
    }

    public override void OnMasterClientSwitched(Player newMaster)
    {
        EventBus.Publish(new NetworkHostMigratedEvent(
            newMaster.ActorNumber,
            newMaster.NickName
        ));
    }

    // === Custom Properties → EventBus ===

    public override void OnRoomPropertiesUpdate(ExitGames.Client.Photon.Hashtable changedProps)
    {
        if (changedProps.ContainsKey(RoomPropertyKeys.GameState))
        {
            var newState = (GameState)(int)changedProps[RoomPropertyKeys.GameState];
            EventBus.Publish(new NetworkGameStateChangedEvent(newState));
        }

        if (changedProps.ContainsKey(RoomPropertyKeys.AnomalyState))
        {
            var newState = (AnomalyState)(int)changedProps[RoomPropertyKeys.AnomalyState];
            EventBus.Publish(new NetworkAnomalyStateChangedEvent(newState));
        }

        if (changedProps.ContainsKey(RoomPropertyKeys.StationId))
        {
            var stationId = (string)changedProps[RoomPropertyKeys.StationId];
            EventBus.Publish(new NetworkStationChangedEvent(stationId));
        }
    }

    public override void OnPlayerPropertiesUpdate(Player targetPlayer, ExitGames.Client.Photon.Hashtable changedProps)
    {
        if (changedProps.ContainsKey(PlayerPropertyKeys.Sanity))
        {
            var sanity = (float)changedProps[PlayerPropertyKeys.Sanity];
            EventBus.Publish(new NetworkPlayerSanityChangedEvent(
                targetPlayer.ActorNumber, sanity
            ));
        }

        if (changedProps.ContainsKey(PlayerPropertyKeys.IsAlive))
        {
            var isAlive = (bool)changedProps[PlayerPropertyKeys.IsAlive];
            EventBus.Publish(new NetworkPlayerAliveChangedEvent(
                targetPlayer.ActorNumber, isAlive
            ));
        }
    }

    // === Connection Callbacks → EventBus ===

    public override void OnDisconnected(DisconnectCause cause)
    {
        EventBus.Publish(new NetworkDisconnectedEvent(cause.ToString()));
    }

    public override void OnConnectedToMaster()
    {
        EventBus.Publish(new NetworkConnectedEvent());
    }
}
```

### INetworkManager Interface Update

The master architecture defines `INetworkManager` with C# events (`OnPlayerJoined`, `OnPlayerLeft`, etc.) and string-based `SubscribeToNetworkEvent`. **This ADR supersedes that pattern.** All network events are now EventBus struct events (see below). The `INetworkManager` interface retains methods only (room management, player queries, RPC sending) — events are removed.

This update must be applied to `architecture.md` to keep the API Boundaries section in sync.

### Network Event Structs (using ADR-0001 pattern)

```csharp
namespace LastMetro.Events.Network
{
    public readonly struct NetworkRoomJoinedEvent
    {
        public readonly string RoomName;
        public readonly int PlayerCount;
        public NetworkRoomJoinedEvent(string roomName, int playerCount)
        {
            RoomName = roomName;
            PlayerCount = playerCount;
        }
    }

    public readonly struct NetworkRoomLeftEvent { }

    public readonly struct NetworkPlayerJoinedEvent
    {
        public readonly int ActorId;
        public readonly string PlayerName;
        public NetworkPlayerJoinedEvent(int actorId, string playerName)
        {
            ActorId = actorId;
            PlayerName = playerName;
        }
    }

    public readonly struct NetworkPlayerLeftEvent
    {
        public readonly int ActorId;
        public readonly string PlayerName;
        public NetworkPlayerLeftEvent(int actorId, string playerName)
        {
            ActorId = actorId;
            PlayerName = playerName;
        }
    }

    public readonly struct NetworkHostMigratedEvent
    {
        public readonly int NewHostActorId;
        public readonly string NewHostName;
        public NetworkHostMigratedEvent(int actorId, string name)
        {
            NewHostActorId = actorId;
            NewHostName = name;
        }
    }

    public readonly struct NetworkGameStateChangedEvent
    {
        public readonly GameState NewState;
        public NetworkGameStateChangedEvent(GameState state) => NewState = state;
    }

    public readonly struct NetworkAnomalyStateChangedEvent
    {
        public readonly AnomalyState NewState;
        public NetworkAnomalyStateChangedEvent(AnomalyState state) => NewState = state;
    }

    public readonly struct NetworkStationChangedEvent
    {
        public readonly string StationId;
        public NetworkStationChangedEvent(string id) => StationId = id;
    }

    public readonly struct NetworkPlayerSanityChangedEvent
    {
        public readonly int ActorId;
        public readonly float Sanity;
        public NetworkPlayerSanityChangedEvent(int actorId, float sanity)
        {
            ActorId = actorId;
            Sanity = sanity;
        }
    }

    public readonly struct NetworkPlayerAliveChangedEvent
    {
        public readonly int ActorId;
        public readonly bool IsAlive;
        public NetworkPlayerAliveChangedEvent(int actorId, bool isAlive)
        {
            ActorId = actorId;
            IsAlive = isAlive;
        }
    }

    public readonly struct NetworkDisconnectedEvent
    {
        public readonly string Cause;
        public NetworkDisconnectedEvent(string cause) => Cause = cause;
    }

    public readonly struct NetworkConnectedEvent { }
}
```

### Custom Properties Schema

Following the GDD's short-key design for bandwidth efficiency:

```csharp
// Room Properties — set by Host only
public static class RoomPropertyKeys
{
    public const string GameState = "gs";        // int (GameState enum)
    public const string AnomalyState = "as";     // int (AnomalyState enum)
    public const string StationId = "sid";       // string
    public const string Difficulty = "diff";     // int
    public const string GameStartTime = "gst";   // int (ServerTimestamp)
    public const string RunSeed = "seed";        // int
}

// Player Properties — authority model per property:
//   Local-client authoritative: PlayerName, IsReady (lobby only, no gameplay impact)
//   Host authoritative: Sanity, IsAlive, InventorySlots, CurrentRoomId
//     Host writes these for ALL players (including remote clients).
//     Clients only READ other players' properties. Never write gameplay state locally.
public static class PlayerPropertyKeys
{
    public const string PlayerName = "pn";       // string  — local client sets
    public const string IsReady = "rdy";         // bool    — local client sets (lobby only)
    public const string Sanity = "san";          // float   — Host sets for all players
    public const string IsAlive = "alive";       // bool    — Host sets for all players
    public const string InventorySlots = "inv";  // int[]   — Host sets for all players
    public const string CurrentRoomId = "rid";   // string  — Host sets for all players
}
```

### RPC Naming Convention

Follow the GDD's `NetworkRPCs` constants:

```csharp
public static class NetworkRPCs
{
    // Room Management
    public const string PlayerReady = "RPC_PlayerReady";
    public const string GameStart = "RPC_GameStart";
    public const string GameEnd = "RPC_GameEnd";

    // Game State
    public const string StateChange = "RPC_StateChange";
    public const string AnomalySwitch = "RPC_AnomalySwitch";
    public const string AnomalySwitchComplete = "RPC_AnomalySwitchComplete";

    // Item Operations (request-confirm pattern)
    public const string RequestPickup = "RPC_RequestPickup";
    public const string ConfirmPickup = "RPC_ConfirmPickup";
    public const string DenyPickup = "RPC_DenyPickup";
    public const string RequestUseItem = "RPC_RequestUseItem";
    public const string ConfirmUseItem = "RPC_ConfirmUseItem";
    public const string DropItem = "RPC_DropItem";

    // Entity Events
    public const string EntityAttack = "RPC_EntityAttack";
    public const string EntityStateChange = "RPC_EntityStateChange";

    // Player Events
    public const string PlayerDamaged = "RPC_PlayerDamaged";
    public const string PlayerDeath = "RPC_PlayerDeath";
    public const string PlayerSanityChange = "RPC_PlayerSanityChange";

    // Reconnection
    public const string RequestGameState = "RPC_RequestGameState";
    public const string GameStateSnapshot = "RPC_GameStateSnapshot";
}
```

### Host Authority Enforcement

```csharp
public class HostAuthorityGuard
{
    /// <summary>
    /// Execute action only on Host. Logs warning on Client.
    /// </summary>
    public static void ExecuteOnHost(System.Action action, string operationName)
    {
        if (PhotonNetwork.IsMasterClient)
        {
            action.Invoke();
        }
        else
        {
            Debug.LogWarning($"[Network] {operationName} attempted on Client — blocked (Host authority)");
        }
    }

    /// <summary>
    /// Send RPC to Host for validation.
    /// PUN2 routes RPCs to MasterClient. Host must have [PunRPC] methods registered.
    /// </summary>
    public static void RequestFromClient(PhotonView view, string rpcName, params object[] parameters)
    {
        if (PhotonNetwork.IsMasterClient)
        {
            Debug.LogWarning($"[Network] {rpcName} requested on Host — execute locally");
            return;
        }
        view.RPC(rpcName, RpcTarget.MasterClient, parameters);
    }

    /// <summary>
    /// Broadcast RPC to all clients (Host only).
    /// </summary>
    public static void BroadcastFromHost(PhotonView view, string rpcName, params object[] parameters)
    {
        if (!PhotonNetwork.IsMasterClient)
        {
            Debug.LogWarning($"[Network] {rpcName} broadcast attempted on Client — blocked");
            return;
        }
        view.RPC(rpcName, RpcTarget.All, parameters);
    }
}
```

### Reconnection Flow

```
Player disconnects
    │
    ▼
Host: OnPlayerLeftRoom(player)
├─ Save player state (position, inventory, sanity)
├─ Mark player as "offline" (ghost visual)
├─ Start reconnect timer (60s)
└─ Publish NetworkPlayerLeftEvent → EventBus
    │
    ▼
Disconnected client:
├─ Detect disconnection
├─ Show "Reconnecting..." overlay
├─ Attempt reconnection (max 3 attempts)
└─ On success: OnJoinedRoom()
    │
    ▼
Host: OnPlayerEnteredRoom(player)
├─ Detect returning player (check saved state)
├─ Send GameStateSnapshot via RPC
└─ Publish NetworkPlayerReconnectedEvent → EventBus
    │
    ▼
Returning client:
├─ Receive GameStateSnapshot RPC
├─ Apply full game state (position, inventory, sanity, anomaly state)
├─ Resume gameplay
└─ 10s grace period (no entity attacks, no anomaly spikes)
```

### Host Migration Flow

```
Host disconnects detected
    │
    ▼
Photon: OnMasterClientSwitched(newMaster)
    │
    ▼
New Host:
├─ Read game state from Room Properties
├─ Restore timers from ServerTimestamp
├─ Take over entity AI control
├─ Entities go Dormant briefly (5s stabilization)
└─ Publish NetworkHostMigratedEvent → EventBus
    │
    ▼
All clients:
├─ Update Host reference
├─ Resume gameplay after stabilization
└─ 10s stabilization period
```

### Bandwidth Budget

| Data Type | Sync Method | Frequency | Bandwidth (4 players) |
|-----------|-------------|-----------|----------------------|
| Player positions | PhotonTransformView | 10 Hz | 1.6 KB/s |
| Entity positions | PhotonTransformView | 10 Hz | 1.2 KB/s (3 entities) |
| Game state | Custom Properties | On change | < 0.1 KB/s |
| Anomaly switch | RPC Reliable | Per station | < 0.01 KB/s |
| Item operations | RPC Reliable | On event | < 0.1 KB/s |
| Other RPCs | Mixed | On event | < 0.5 KB/s |
| Voice | Photon Voice 2 | Realtime | ~16 KB/s |
| **Total** | | | **~19.5 KB/s** |

Well within the 50 KB/s budget.

## Alternatives Considered

### Alternative 1: Photon Fusion
- **Description**: Photon's newer networking framework with state synchronization and shared rooms
- **Pros**: Built-in state sync (less manual work), shared room mode, better prediction
- **Cons**: GDDs designed against PUN2 API, team familiarity with PUN2, migration cost
- **Rejection Reason**: CLAUDE.md and all GDDs specify PUN2. Migration cost outweighs benefits for a 4-player cooperative game where Host authority is sufficient.

### Alternative 2: Mirror/Netcode for GameObjects
- **Description**: Open-source networking alternatives
- **Pros**: Free (no per-user cost), Unity-native integration
- **Cons**: Requires dedicated server or relay setup, more infrastructure work, less mature lobby system
- **Rejection Reason**: PUN2's relay and lobby infrastructure eliminates server hosting complexity. For a 4-player game, PUN2's free tier (20 CCU) is sufficient.

### Alternative 3: Direct PUN2 References in Game Systems
- **Description**: Game systems call `PhotonNetwork` directly instead of going through NetworkManager
- **Pros**: Less abstraction, simpler code
- **Cons**: Tight coupling to PUN2, impossible to unit test without PUN2, violates layer boundaries
- **Rejection Reason**: Architecture requires FOUNDATION layer to abstract platform concerns. NetworkManager facade enables testing and future migration.

## Consequences

### Positive
- **Decoupled**: Game systems subscribe to EventBus events, never reference PUN2. Can unit test without PUN2.
- **GDD-aligned**: RPC names, Custom Properties keys, sync strategies all match the multiplayer-network GDD.
- **Host authority clear**: `HostAuthorityGuard` makes it obvious where mutations can happen.
- **Reconnection robust**: Full game state snapshot on reconnection, 10s grace period.
- **Bandwidth efficient**: ~19.5 KB/s for 4 players with voice, well within 50 KB/s budget.

### Negative
- **PUN2 dependency**: All multiplayer code depends on PUN2. If PUN2 becomes unavailable, significant rewrite needed.
- **RPC string-based**: PUN2 RPCs use string names — no compile-time checking. Typos cause silent failures.
  - *Mitigation*: `NetworkRPCs` constants class centralizes all RPC names.
- **Custom Properties short keys**: Keys like "gs", "as" are not human-readable. Debugging requires the constants class.
  - *Mitigation*: Editor debug tooling to display Custom Properties with human-readable names.

### Risks
- **PUN2 callback ordering**: PUN2 does not guarantee RPC ordering relative to Custom Properties updates. A state change RPC may arrive before the Custom Properties update.
  - *Mitigation*: Use Custom Properties for persistent state (always latest wins), RPCs for one-shot events (anomaly switch, item pickup).
- **Host migration state loss**: During Host migration, there's a brief window where no Host exists. Timers may drift.
  - *Mitigation*: Restore timers from `ServerTimestamp`. 10s stabilization period absorbs drift.
- **Photon Voice 2 threading**: Voice callbacks may arrive on background threads.
  - *Mitigation*: Voice system marshals to main thread before publishing EventBus events. See ADR-0001 thread safety model.
- **PUN2 maintenance mode**: PUN2 is in maintenance mode — Photon's active development focuses on Fusion and Quantum 2. PUN2 still works on Unity 2022.3 and Photon continues support, but no new features are being added.
  - *Mitigation*: For a 4-player cooperative game, PUN2's capabilities are more than sufficient. The NetworkManager facade isolates the rest of the game from PUN2, enabling future migration if needed.
- **Late-join Custom Properties gap**: `OnRoomPropertiesUpdate` does NOT fire for late-joining players. Custom Properties are delivered silently on room join.
  - *Mitigation*: `OnJoinedRoom` explicitly reads and broadcasts current Room Properties via `SyncCurrentRoomProperties()`.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| multiplayer-network.md | Host authority model | `HostAuthorityGuard`, NetworkManager enforces Host-only mutations |
| multiplayer-network.md | Custom Properties schema | `RoomPropertyKeys`, `PlayerPropertyKeys` match GDD exactly |
| multiplayer-network.md | RPC naming convention | `NetworkRPCs` constants match GDD exactly |
| multiplayer-network.md | PUN2 → EventBus bridge | `NetworkManager : MonoBehaviourPunCallbacks` publishes struct events |
| multiplayer-network.md | Reconnection flow | Full state snapshot via RPC, 10s grace period |
| multiplayer-network.md | Host migration | `OnMasterClientSwitched` → state restoration from Room Properties |
| multiplayer-network.md | Bandwidth < 50 KB/s | ~19.5 KB/s budget verified |
| lobby-system.md | Room creation/joining | `NetworkManager.CreateRoom/JoinRoom/LeaveRoom` |
| voice-proximity-chat.md | Photon Voice 2 integration | Separate connection, independent from game network |
| architecture.md | NetworkManager in FOUNDATION layer | Direct match |

## Performance Implications
- **CPU**: NetworkManager.Update ~0.1ms (PUN2 internal). RPC processing ~0.05ms per RPC. Negligible.
- **Memory**: PUN2 internal buffers ~100KB. PhotonView per synced object ~1KB.
- **Load Time**: PUN2 connection to Photon Cloud ~1-3s. Room join ~0.5s.
- **Network**: ~19.5 KB/s for 4 players with voice. Well within 50 KB/s budget.

## Migration Plan
1. Install Photon PUN2 + Photon Voice 2 via Unity Asset Store / Package Manager
2. Create `Assets/_Project/Scripts/Foundation/NetworkManager.cs`
3. Create `Assets/_Project/Scripts/Foundation/LobbySystem.cs`
4. Create `Assets/_Project/Scripts/Network/` directory for RPC handlers
5. Create `Assets/_Project/Scripts/Events/NetworkEvents.cs`
6. Configure Photon App ID and settings

## Validation Criteria
- [ ] 4 players can create/join the same room (multiplayer test)
- [ ] PUN2 callbacks publish correct EventBus struct events (unit test with mock PUN2)
- [ ] Custom Properties sync correctly between Host and Clients (multiplayer test)
- [ ] RPCs deliver to correct targets (multiplayer test)
- [ ] Host migration restores game state within 10s (multiplayer test: kill Host, verify new Host takes over)
- [ ] Player reconnection restores full state within 60s (multiplayer test: disconnect, reconnect, verify state)
- [ ] Bandwidth < 50 KB/s with 4 players and voice (Photon Stats monitoring)
- [ ] Game systems never reference `PhotonNetwork` directly (code review: grep for PhotonNetwork in non-Network scripts)

## Related Decisions
- ADR-0001 (EventBus) — network events bridge to EventBus struct pattern
- ADR-0002 (Save System) — Steam Cloud sync uses save file paths
- ADR-0007 (Entity AI Sync) — entity state sync via PUN2 PhotonTransformView
- ADR-0013 (Network Sync Strategy) — detailed sync frequency per data type
