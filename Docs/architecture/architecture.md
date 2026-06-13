# 末班地铁 (Last Metro) — Master Architecture

## Document Status
- Version: 1.1
- Last Updated: 2026-06-12
- Engine: Unity 2022.3 LTS + URP
- GDDs Covered: 34/34
- ADRs Written: 14/14 (all Required ADRs complete)
- Technical Director Sign-Off: 2026-06-12 — APPROVED WITH CONDITIONS
- Lead Programmer Feasibility: [PENDING]

---

## Architecture Principles

1. **Host-Authoritative Multiplayer** — All game state mutations (entity AI, anomaly switching, item pickup, sanity calculation, puzzle solving) happen on the Host. Clients receive sync data and render locally. This prevents cheating and simplifies state reconciliation.

2. **Event-Driven Decoupling** — Systems communicate via a central EventBus using Subscribe/Unsubscribe/Publish. No system directly references another system's concrete type at compile time. This enables independent testing and reduces merge conflicts.

3. **ScriptableObject Data Layer** — All tuning data (entity configs, difficulty curves, station templates, item definitions, rule text) lives in ScriptableObjects. Designers can adjust values without touching code. All SO fields must have default values for backward compatibility.

4. **Single-Scene Gameplay, Multi-Scene Architecture** — The game uses Unity's additive scene loading: a persistent management scene (GameManager, AudioManager, NetworkManager) + a SubwayCar scene + a Station scene loaded additively. This enables clean memory management via Addressables.

5. **Performance Budget Enforcement** — Every system has a documented CPU/GPU budget. The architecture must enforce these at design time, not discover them at profiling time. Key constraints: 500K triangles visible, 800 Draw Calls, 2.2GB memory, 8 real-time lights.

---

## System Layer Map

```
┌─────────────────────────────────────────────────────────────────────┐
│  PRESENTATION LAYER                                                 │
│  PlayerHUD (26), TeamStatusPanel (27), MenuSystem (28),             │
│  RuleReadingUI (29), SignageUI (30), PostProcessing (31),           │
│  EntityVisuals (32)                                                  │
├─────────────────────────────────────────────────────────────────────┤
│  FEATURE LAYER                                                      │
│  AnomalyDetection (1), AnomalySwitching (2), RuleHorror (3),        │
│  EntitySystem (4), WatcherGaze (5), SanitySystem (6),               │
│  ResourceSystem (7), PuzzleSystem (8), InventorySystem (10),        │
│  InteractionSystem (11), ReadableItems (15), AmbientNarrative (16), │
│  RunFlow (23), DifficultyManager (24), Flashlight (34)              │
├─────────────────────────────────────────────────────────────────────┤
│  CORE LAYER                                                         │
│  PlayerController (9), PlayerState (12), StationGeneration (13),    │
│  TerrorDirector (21)                                                │
├─────────────────────────────────────────────────────────────────────┤
│  FOUNDATION LAYER                                                   │
│  GameStateManagement (22), AudioManagement (20), SaveSystem (25),   │
│  SteamIntegration (33), StationData (14), EventBus,                 │
│  NetworkManager, LobbySystem                                        │
├─────────────────────────────────────────────────────────────────────┤
│  PLATFORM LAYER                                                     │
│  Unity 2022.3 LTS, URP, Photon PUN2, FMOD, Addressables, NavMesh  │
└─────────────────────────────────────────────────────────────────────┘
```

### Layer Assignment Rationale

| System | Layer | Reason |
|--------|-------|--------|
| **GameStateManagement (22)** | FOUNDATION | All systems depend on game state. Must boot first. |
| **AudioManagement (20)** | FOUNDATION | FMOD integration is a platform concern. All systems play audio. |
| **SaveSystem (25)** | FOUNDATION | Persistence is a cross-cutting concern. |
| **SteamIntegration (33)** | FOUNDATION | Platform integration, graceful degradation required. |
| **StationData (14)** | FOUNDATION | Data layer for all station configurations. |
| **EventBus** | FOUNDATION | Core communication mechanism for all layers. |
| **PlayerController (9)** | CORE | Physics-based movement, input handling. Foundation for all player interactions. |
| **PlayerState (12)** | CORE | Health model, status effects. Feature systems read/write player state. |
| **StationGeneration (13)** | CORE | Scene loading, item spawning, exit management. Feature systems operate within generated stations. |
| **TerrorDirector (21)** | CORE | Tension calculation drives audio and visual systems across layers. |
| **AnomalyDetection (1)** | FEATURE | Gameplay mechanic. Reads from CORE (raycast) and writes to FEATURE (sanity, rule). |
| **AnomalySwitching (2)** | FEATURE | State machine for normal/abnormal. Publishes events consumed by FEATURE and PRESENTATION. |
| **RuleHorror (3)** | FEATURE | Rule system. Consumes anomaly state, publishes violation events. |
| **EntitySystem (4)** | FEATURE | Entity AI. Runs on Host, syncs to clients. |
| **WatcherGaze (5)** | FEATURE | Gaze detection. Reads from CORE (camera), writes to FEATURE (entity state). |
| **SanitySystem (6)** | FEATURE | Sanity tracking. Reads from FEATURE (events), writes to PRESENTATION (post-processing). |
| **ResourceSystem (7)** | FEATURE | Item effects. Strategy pattern for different item types. |
| **PuzzleSystem (8)** | FEATURE | Puzzle mechanics. Independent of other FEATURE systems. |
| **InventorySystem (10)** | FEATURE | Item storage. Consumes from InteractionSystem. |
| **InteractionSystem (11)** | FEATURE | Raycast + priority system. Bridges CORE (physics) and FEATURE (items). |
| **ReadableItems (15)** | FEATURE | Readable content. Consumes anomaly state for content switching. |
| **AmbientNarrative (16)** | FEATURE | Broadcasts and whispers. Consumes anomaly and sanity state. |
| **RunFlow (23)** | FEATURE | Run lifecycle. Orchestrates FEATURE systems across stations. |
| **DifficultyManager (24)** | FEATURE | DDA system. Reads from RunFlow, publishes config changes. |
| **Flashlight (34)** | FEATURE | Battery and light management. Integrates with CORE (post-processing). |
| **PlayerHUD (26)** | PRESENTATION | Pure UI. Reads from FEATURE systems via events. |
| **TeamStatusPanel (27)** | PRESENTATION | Pure UI. Reads from multiplayer sync. |
| **MenuSystem (28)** | PRESENTATION | Pure UI. Manages menu screens. |
| **RuleReadingUI (29)** | PRESENTATION | Pure UI. Pauses game, displays rules. |
| **SignageUI (30)** | PRESENTATION | World-space UI. Reads from FEATURE (anomaly state). |
| **PostProcessing (31)** | PRESENTATION | URP Volume management. Reads from FEATURE systems. |
| **EntityVisuals (32)** | PRESENTATION | Entity rendering. Reads from FEATURE (entity state). |

### Cross-Layer Dependency Rules

- **PRESENTATION** may read from **FEATURE** and **CORE** via events and interfaces only.
- **FEATURE** may read from **CORE** and **FOUNDATION** via interfaces only.
- **CORE** may read from **FOUNDATION** via interfaces only.
- **FOUNDATION** may read from **PLATFORM** only.
- **No upward dependencies.** PRESENTATION must not be referenced by FEATURE.
- **No skip-layer dependencies.** FEATURE must not reference PLATFORM directly.

---

## Module Ownership

### FOUNDATION LAYER

| Module | Owns | Exposes | Consumes | Engine APIs |
|--------|------|---------|----------|-------------|
| **GameStateManagement** | Current GameState, transition table, `_isTransitioning` flag | `IGameState`: CurrentState, TransitionTo(newState), Subscribe/Unsubscribe | Unity SceneManager (async load) | `SceneManager.LoadSceneAsync`, `Time.timeScale`, `AudioListener.pause` |
| **AudioManagement** | FMOD bus structure, volume levels, active events, priority queue | `IAudioManager`: Play2D/3D, SetParameter, SetSnapshot, Fade, Pause/Resume | GameState (state-driven snapshots), TerrorDirector (tension parameter) | FMOD Studio API |
| **SaveSystem** | Save file paths, write queue, version chain | `ISaveSystem`: LoadAsync, SaveAsync, HasSave, DeleteSave | None (bottom of stack) | `Application.persistentDataPath`, `File.ReadAllText/WriteAllText` |
| **SteamIntegration** | Steam availability flag, achievement cache, cloud sync state | `ISteamManager`: UnlockAchievement, SyncCloud, DetectConflict | SaveSystem (cloud sync) | Steamworks.NET |
| **StationData** | StationData dictionary, RuleSet definitions | `IStationData`: GetStation(stationId), GetAllStations | None (data layer) | ScriptableObject |
| **EventBus** | Subscriber lists per event type | `Subscribe<T>`, `Unsubscribe<T>`, `Publish<T>` | None (infrastructure) | None |
| **NetworkManager** | Photon connection state, room data, player sync data, RPC registry | `INetworkManager`: CreateRoom, JoinRoom, LeaveRoom, GetLocalPlayer, GetAllPlayers, SendRPC, SubscribeToNetworkEvent | GameState (state sync), SteamIntegration (friend invite) | Photon PUN2 API |
| **LobbySystem** | Lobby state, ready states, countdown | `ILobbyManager`: CreateRoom, JoinRoom, LeaveRoom, ToggleReady, ForceStart, IsInLobby, AreAllReady | NetworkManager (room operations), GameState (lobby state) | Photon PUN2 API |

### CORE LAYER

| Module | Owns | Exposes | Consumes | Engine APIs |
|--------|------|---------|----------|-------------|
| **PlayerController** | Movement state, stamina, camera rotation, CharacterController | `IPlayerController`: MovementState, Stamina, IsGrounded, ForceCrouch | Input (WASD, Shift, C, E, Mouse), GameState (pause lock) | `CharacterController`, `Physics.Raycast`, `Input` |
| **PlayerState** | HP (0-100), current tier, status effects, downed timer | `IPlayerState`: CurrentHP, CurrentTier, ApplyDamage, ApplyStatusEffect, StartRescue | Injected `IDifficultyManager` (via constructor, not direct reference); PostProcessing (visual effects via EventBus) | `MonoBehaviour` |
| **StationGeneration** | Current station scene, item/puzzle/NPC/exit registries | `IStationGeneration`: LoadStation, UnloadStation, GetRegistry | StationData (templates), AnomalySwitching (exit state), DifficultyManager (spawn config) | Addressables (additive scene load/unload) |
| **SpawnManager** | Registered player list, spawn point assignments | `ISpawnManager`: RegisterPlayer, UnregisterPlayer, TeleportPlayersToStation, TeleportPlayersToTrain | StationGeneration (spawn points), PlayerController (player references) | None |
| **SceneLoader** | Load/unload handles, retry state | `ISceneLoader`: LoadStationAsync, UnloadStationAsync, ValidateKey | NetworkManager (RoomProperties for station key sync), LoadingScreen (progress) | Addressables API |
| **StationCleanupRegistry** | Non-MonoBehaviour unsubscribe actions per station | `TrackSubscription(Action)`, `UnsubscribeAll()` | EventBus (subscription tracking) | None |
| **TerrorDirector** | Tension value (0-1), GamePhase, sine wave timer | `ITerrorDirector`: CurrentTension, CurrentPhase, TriggerSpike | SanitySystem (team min sanity), AnomalySwitching (anomaly intensity), EntitySystem (proximity) | None (pure math) |

### FEATURE LAYER

| Module | Owns | Exposes | Consumes | Engine APIs |
|--------|------|---------|----------|-------------|
| **AnomalyDetection** | Difference list, per-player gaze progress | `IAnomalyDetection`: HasPlayerDetected, GetGazeProgress | AnomalySwitching (SwitchComplete rebuilds list), StationData (difference definitions) | `Physics.Raycast` |
| **AnomalySwitching** | Current state (Dormant/Normal/Switching/Abnormal), anomaly intensity (0-1), timer | `IAnomalySwitching`: CurrentState, AnomalyIntensity | RunFlow (station lifecycle), GameState (pause behavior) | Coroutine |
| **RuleHorror** | Rule states, discovery status, verification status | `IRuleSystem`: GetCurrentVariant, DiscoverRule, CheckViolation | AnomalySwitching (abnormal state), StationData (rule definitions) | None |
| **EntitySystem** | Active entities, spawn points, entity configs | `IEntitySystem`: GetActiveEntities, SpawnEntity, DespawnAll | WatcherGaze (frozen state), AnomalySwitching (spawn trigger), DifficultyManager (config) | `NavMeshAgent`, `Physics.Raycast` |
| **WatcherGaze** | Per-entity gaze state (watched/unwatched) | `IGazeDetection`: IsBeingWatched, GetWatchingPlayers | PlayerController (camera direction), EntitySystem (entity positions) | `Physics.Raycast` |
| **SanitySystem** | Current sanity (0-100), current tier, collapsed state | `ISanitySystem`: ApplySanityChange, StartRescue | AnomalySwitching (drain near anomaly), EntitySystem (drain near entity), RuleHorror (violation penalty) | None |
| **ResourceSystem** | Item effect registry | `IResourceSystem`: TryUseItem, CanUseItem | InventorySystem (item access), SanitySystem (sedative effect), Flashlight (battery effect) | None |
| **PuzzleSystem** | Puzzle states, solution data | `IPuzzleSystem`: GetPuzzleState, TrySolve | AnomalySwitching (abnormal solutions), StationData (puzzle configs) | None |
| **InventorySystem** | 6 inventory slots, item stacks | `IInventorySystem`: AddItem, RemoveItem, GetSlot | InteractionSystem (pickup trigger), ResourceSystem (use trigger) | None |
| **InteractionSystem** | Current target, interaction progress | `IInteractionSystem`: GetCurrentTarget, StartInteraction, CancelInteraction | PlayerController (raycast origin), InventorySystem (pickup destination) | `Physics.Raycast` |
| **ReadableItems** | Readable item states, read history | `IReadableItemSystem`: GetCurrentContent, HasBeenRead | AnomalySwitching (content version), RuleHorror (fragment discovery) | None |
| **AmbientNarrative** | Active broadcasts, whisper timer | `IAmbientNarrative`: PlayBroadcast, StopBroadcast | AnomalySwitching (broadcast version), SanitySystem (whisper trigger) | FMOD |
| **RunFlow** | RunPhase, station index, countdown timer, station results | `IRunFlow`: CurrentPhase, CurrentStationIndex, StartRun | GameStateManagement (state transitions), StationGeneration (station loading), DifficultyManager (config) | Coroutine |
| **DifficultyManager** | Current DifficultyConfig, DDA modifier | `IDifficultyManager`: GetCurrentConfig, GetDDAModifier | RunFlow (station index, performance metrics) | None |
| **Flashlight** | Battery (0-100), toggle state, light intensity | `IFlashlightSystem`: Toggle, AddBattery, CurrentBattery | DifficultyManager (drain multiplier), PostProcessing (light effects) | `Light` component |

### PRESENTATION LAYER

| Module | Owns | Exposes | Consumes | Engine APIs |
|--------|------|---------|----------|-------------|
| **PlayerHUD** | HUD element visibility states | `IPlayerHUD`: SetVisible, UpdateSanityDisplay, ShowCountdown | SanitySystem (sanity/tier), InventorySystem (slots), RunFlow (countdown/station), InteractionSystem (prompt) | UI Toolkit (UXML/USS) |
| **TeamStatusPanel** | Teammate status display states | `ITeamStatusPanel`: UpdateTeammateSanity, SetTeammateDead | Multiplayer sync (player data), SanitySystem (teammate sanity) | UI Toolkit |
| **MenuSystem** | Current menu screen, settings state | `IMenuSystem`: ShowMainMenu, ShowPauseMenu, OpenSettings | GameStateManagement (state transitions), SaveSystem (settings persistence) | UI Toolkit |
| **RuleReadingUI** | UI open/close state, displayed rules | `IRuleReadingUI`: Open, Close, IsOpen | RuleHorror (rule data), GameStateManagement (pause on open) | UI Toolkit |
| **SignageUI** | Active signage panels, simplified display state | `ISignageUI`: none (reactive to player proximity) | AnomalySwitching (abnormal content), PlayerController (distance/LOS) | World Space Canvas, TextMeshPro |
| **PostProcessing** | Active effect sources, resolved intensities per channel | `IPostProcessingManager`: RegisterSource, UnregisterSource, SetChannelIntensity | SanitySystem (sanity effects), AnomalySwitching (anomaly effects), Flashlight (light effects), EntitySystem (proximity effects) | URP Volume, Shader Graph |
| **EntityVisuals** | Entity visual phases, VFX states | `IEntityVisuals`: GetCurrentPhase, IsVisible | EntitySystem (entity state), AnomalySwitching (visual phase intensity) | URP Shader Graph, Particle System |

---

## Data Flow

### 1. Frame Update Path

```
Input (WASD, Mouse, Keys)
  │
  ▼
PlayerController.Update()
  ├── CharacterController.Move() → Physics collision
  ├── Camera rotation (pitch/yaw)
  ├── Interaction raycast → InteractionSystem
  └── Stamina calculation

InteractionSystem.Update()
  ├── Raycast from camera center (2.5m, Interactable layer)
  ├── Priority sorting
  └── Update prompt UI → PlayerHUD

SanitySystem.Update() [Host only]
  ├── Calculate drain sources (darkness, entity proximity, rule violation)
  ├── Apply SanityMultiplier (low sanity = faster drain)
  └── Publish SanityChanged → EventBus

TerrorDirector.Update() [10Hz, Host only]
  ├── T_base = Baseline + Amplitude * sin(2π * t / Period)
  ├── T_final = T_base * SanityDampener + T_anomaly + T_entity
  └── Write to FMOD "TensionLevel" parameter

PostProcessing.Update()
  ├── Collect all active effect sources
  ├── Max-value blend per channel
  ├── Smoothstep interpolation for transitions
  └── Write to URP Volume

EntitySystem.Update() [Host only, 2Hz path update]
  ├── Target selection (nearest non-collapsed player)
  ├── NavMeshAgent.SetDestination()
  ├── State machine transitions
  └── IPunObservable sync (10Hz)
```

### 2. Event/Signal Path

```
EventBus (static, type-based routing)

Key Event Flows:

AnomalySwitching.SwitchComplete
  ├── → StationGeneration: Rebuild item/exit registries
  ├── → AnomalyDetection: Rebuild difference list
  ├── → RuleHorror: Switch to abnormal rule variants
  ├── → ReadableItems: Switch to abnormal content
  ├── → AmbientNarrative: Switch to abnormal broadcasts
  ├── → SignageUI: Apply distortion effects
  ├── → PostProcessing: Register anomaly effect source
  └── → TerrorDirector: Trigger anomaly spike

SanitySystem.SanityChanged
  ├── → PlayerHUD: Update sanity bar
  ├── → TeamStatusPanel: Update teammate sanity
  ├── → TerrorDirector: Update SanityDampener
  └── → PostProcessing: Update sanity effect source

EntitySystem.PlayerKilled
  ├── → SanitySystem: Apply -20 sanity to all players
  ├── → RunFlow: Update alive player count
  └── → PlayerState: Apply damage

InteractionSystem.InteractionCompleted
  ├── → InventorySystem: Add picked-up item
  ├── → ReadableItems: Mark as read
  └── → PuzzleSystem: Attempt solve

RunFlow.CountdownTick
  ├── → PlayerHUD: Update countdown display
  └── → AudioManagement: Play countdown sound
```

### 3. Save/Load Path

```
Save Triggers:
  ├── Settings change → settings.json (0.5s debounce)
  ├── Run end → progress.json (once)
  ├── Unlock → progress.json (once)
  ├── Exit game → both files
  └── Auto-save → progress.json every 60s (non-Playing states)

Save Flow:
  GameStateManagement.StateExited(Playing)
    └── → SaveSystem.SaveAsync("progress.json", progressData)
          ├── Serialize to JSON
          ├── Write to .tmp file
          ├── Verify content matches
          ├── Atomic rename to final filename
          └── Copy to .bak backup

Load Flow:
  Game boot
    ├── SaveSystem.LoadAsync("settings.json") → MenuSystem
    ├── SaveSystem.LoadAsync("progress.json") → SteamIntegration (achievements)
    └── SteamIntegration.PullFromCloud() → conflict detection

Data Ownership:
  ├── settings.json: MenuSystem owns serialization
  ├── progress.json: RunFlow + SteamIntegration own serialization
  └── metadata.json: SaveSystem auto-generates
```

### 4. Network Sync Flow

```
Host-Authoritative Model:
  All game state mutations happen on Host.
  Clients receive sync data and render locally.

Sync Channels:

1. Player State Sync (Photon Custom Properties)
   ├── Sync frequency: On change (not per-frame)
   ├── Data: HP, Sanity, IsAlive, InventorySlots
   ├── Trigger: SanityEvents.Changed, PlayerState.HPChanged
   └── Latency: ~100ms (Photon round-trip)

2. Entity State Sync (IPunObservable + RPC)
   ├── Position/Rotation: 10Hz via PhotonTransformView (28 bytes/entity)
   ├── State changes: RPC on change (Dormant/Idle/Hunting/Frozen/Attacking/Despawn)
   ├── Target selection: Host-only, synced via state
   └── Bandwidth: < 1KB/s for 2 watchers

3. Anomaly State Sync (RPC)
   ├── SwitchBegin: RPC Reliable (~50 bytes)
   ├── SwitchComplete: RPC Reliable (~50 bytes)
   ├── AnomalyIntensity: Not synced (calculated locally from time)
   └── False Anomaly: RPC to trigger visual-only flicker

4. Run Flow Sync (RPC + Custom Properties)
   ├── Phase transitions: RPC Reliable
   ├── Countdown: Custom Properties (synced every 1s)
   ├── Station index: Custom Properties
   └── Station results: RPC at station end

5. Game State Sync (Custom Properties)
   ├── GameState: Custom Properties (synced on change)
   ├── AnomalyState: Custom Properties (synced on change)
   ├── StationId: Custom Properties (synced on change)
   └── RunSeed: Custom Properties (set at run start)

Reconnection Flow:
  1. Client reconnects to Photon room
  2. Host detects PlayerReconnected event
  3. Host sends RPC_GameStateSnapshot with:
     - Current GameState, AnomalyState, StationId
     - All player HP/Sanity/Inventory
     - All entity positions/states
     - RunFlow phase, countdown, station index
     - TerrorDirector tension and timer
  4. Client applies snapshot and resumes
  5. 10s grace period: no anomaly spikes, no entity attacks

Host Migration Flow:
  1. Photon auto-migrates MasterClient
  2. New Host reads Custom Properties for game state
  3. New Host takes over entity AI (entities go Dormant briefly)
  4. New Host restores timers from ServerTimestamp
  5. 10s stabilization period before gameplay resumes
```

### 5. Initialization Order

```
Boot Sequence (DontDestroyOnLoad scene):

1. EventBus            — static, no dependencies
2. GameStateManagement — subscribes to SceneManager events
3. AudioManagement     — initializes FMOD
4. SaveSystem          — loads settings.json
5. SteamIntegration    — initializes Steamworks (try-catch)
6. StationData         — loads all ScriptableObjects
7. PostProcessing      — finds URP Volume in scene

Game Start (after MainMenu → Playing):

8.  NetworkManager     — connects to Photon
9.  LobbySystem        — creates/joins room
10. RunFlow            — initializes run state
11. DifficultyManager  — loads DifficultyConfig for station 0
12. StationGeneration  — loads station scene (additive)
13. PlayerController   — spawns player prefab
14. PlayerState        — initializes HP
15. SanitySystem       — initializes sanity
16. InventorySystem    — clears slots
17. Flashlight         — initializes battery
18. EntitySystem       — registers spawn points
19. AnomalySwitching   — starts Dormant → Normal transition
20. TerrorDirector     — starts tension sine wave
21. AnomalyDetection   — builds difference list
22. RuleHorror         — loads rule variants
23. ReadableItems      — registers readable items
24. AmbientNarrative   — starts normal ambient
25. PlayerHUD          — shows HUD elements
26. TeamStatusPanel    — shows teammate status
```

---

## API Boundaries

### FOUNDATION Layer Interfaces

```csharp
// EventBus — Foundation, no dependencies
public static class EventBus
{
    public static void Subscribe<T>(Action<T> handler) where T : struct;
    public static void Unsubscribe<T>(Action<T> handler) where T : struct;
    public static void Publish<T>(T evt) where T : struct;
}

// IGameState — Foundation
public interface IGameState
{
    GameState CurrentState { get; }
    bool TransitionTo(GameState newState);
    event Action<GameState, GameState> OnStateChanged;
}

// IAudioManager — Foundation
public interface IAudioManager
{
    void Play2D(string eventPath);
    void Play3D(string eventPath, Vector3 position);
    void SetGlobalParameter(string name, float value);
    void SetSnapshot(string snapshotPath);
    void FadeInAmbience(string eventPath, float duration);
    void FadeOutAmbience(string eventPath, float duration);
    void PauseAll();
    void ResumeAll();
}

// ISaveSystem — Foundation (see ADR-0002)
public interface ISaveSystem
{
    Task<T> LoadAsync<T>(SaveDataType type) where T : class, new();
    Task SaveAsync<T>(SaveDataType type, T data) where T : class;
    bool HasSave(SaveDataType type);
    void DeleteSave(SaveDataType type);
    string GetSaveDirectory();
    // Events via EventBus: SaveCompletedEvent, SaveFailedEvent, SaveLoadCompletedEvent
}

public enum SaveDataType
{
    Settings,   // settings.json
    Progress,   // progress.json
    Metadata    // metadata.json
}

// IStationData — Foundation
public interface IStationData
{
    StationData GetStation(string stationId);
    IReadOnlyList<StationData> GetAllStations();
}
```

### CORE Layer Interfaces

```csharp
// IPlayerController — Core (see ADR-0005)
public interface IPlayerController
{
    PlayerMovementState CurrentMovementState { get; }
    float CurrentStamina { get; }
    float NoiseLevel { get; }
    bool IsGrounded { get; }
    bool IsInteracting { get; }
    Transform CameraTransform { get; }
    Vector3 Velocity { get; }

    void DisableControls();
    void EnableControls();
    void ForceCrouch();
    void ForceStand();

    event Action<PlayerMovementState> OnStateChanged;
    event Action<float> OnStaminaChanged;
    event Action OnStaminaExhausted;
}

public enum PlayerMovementState
{
    Idle, Walking, Running, Crouching, CrouchWalking,
    ForcedWalk, Interacting, Disabled
}

// IPlayerState — Core
public interface IPlayerState
{
    float CurrentHP { get; }
    HealthTier CurrentTier { get; }
    bool IsDowned { get; }
    bool IsDead { get; }
    void ApplyDamage(float baseDamage, DamageType type);
    void ApplyStatusEffect(StatusEffectType type, float duration);
    void StartRescue();
    void CancelRescue();
    event Action<float> OnHPChanged;
    event Action<HealthTier> OnTierChanged;
}

// IStationGeneration — Core (see ADR-0006)
public interface IStationGeneration
{
    Task LoadStation(string stationId);
    Task UnloadStation();
    StationRegistry GetRegistry();
    event Action OnStationLoaded;
    event Action OnStationUnloaded;
}

// ISpawnManager — Core (see ADR-0006)
public interface ISpawnManager
{
    void RegisterPlayer(PlayerController player);
    void UnregisterPlayer(PlayerController player);
    void TeleportPlayersToStation(StationSpawnPoints spawnPoints);
    void TeleportPlayersToTrain(TrainSpawnPoints spawnPoints);
}

// ISceneLoader — Foundation (see ADR-0006)
public interface ISceneLoader
{
    Task<SceneInstance> LoadStationAsync(string stationKey);
    Task UnloadStationAsync(AsyncOperationHandle<SceneInstance> handle);
    bool ValidateKey(string stationKey);
    event Action<string> OnLoadFailed;
}

// ITerrorDirector — Core
public interface ITerrorDirector
{
    float CurrentTension { get; }
    GamePhase CurrentPhase { get; }
    void TriggerSpike(float intensity, float decayTime);
    void SetGamePhase(GamePhase phase);
    event Action<float> OnTensionChanged;
    event Action OnSilenceBegin;
    event Action OnSilenceEnd;
}
```

### FEATURE Layer Interfaces

```csharp
// IAnomalySwitching — Feature
public interface IAnomalySwitching
{
    AnomalyState CurrentState { get; }
    float AnomalyIntensity { get; }
    event Action OnSwitchBegin;
    event Action OnSwitchComplete;
    event Action OnFalseAnomaly;
}

// ISanitySystem — Feature
public interface ISanitySystem
{
    float CurrentSanity { get; }
    SanityTier CurrentTier { get; }
    bool IsCollapsed { get; }
    void ApplySanityChange(float amount);
    void StartRescue();
    void CancelRescue();
    float GetSanityNormalized();
    event Action<float> OnSanityChanged;
    event Action<SanityTier> OnTierChanged;
}

// IEntitySystem — Feature
public interface IEntitySystem
{
    IReadOnlyList<EntityBase> GetActiveEntities();
    IReadOnlyList<EntityBase> GetEntitiesInRange(Vector3 position, float range);
    int GetActiveEntityCount();
    void SpawnEntity(EntityType type, Vector3 position);
    void DespawnEntity(int entityId);
    void DespawnAll();
    event Action<EntityBase> OnEntitySpawned;
    event Action<EntityBase> OnEntityDespawned;
    event Action<int> OnPlayerKilled;
}

// IRuleSystem — Feature
public interface IRuleSystem
{
    RuleVariant GetCurrentVariant(string ruleId);
    bool IsRuleDiscovered(string ruleId);
    RuleVerificationStatus GetVerificationStatus(string ruleId);
    RuleDisplayData GetRuleDisplayData(string ruleId);
    void DiscoverRule(string ruleId);
    void CheckViolation(string ruleId, ViolationContext context);
    IReadOnlyList<RuleContradiction> GetContradictions();
    int GetFragmentCount();
    event Action<string> OnRuleDiscovered;
    event Action<string, ViolationResult> OnViolationOccurred;
}

// IInventorySystem — Feature
public interface IInventorySystem
{
    bool AddItem(ItemData item);
    bool RemoveItem(int slotIndex);
    InventorySlot GetSlot(int index);
    int SlotCount { get; }
    event Action<int, InventorySlot> OnSlotChanged;
    event Action OnInventoryFull;
}

// IInteractionSystem — Feature
public interface IInteractionSystem
{
    IInteractable GetCurrentTarget();
    void StartInteraction();
    void CancelInteraction();
    bool IsInteracting { get; }
    event Action<IInteractable> OnTargetChanged;
    event Action<IInteractable> OnInteractionStarted;
    event Action<IInteractable> OnInteractionCompleted;
    event Action<IInteractable> OnInteractionCancelled;
}

// IRunFlow — Feature
public interface IRunFlow
{
    RunPhase CurrentPhase { get; }
    int CurrentStationIndex { get; }
    float CountdownTimer { get; }
    void StartRun();
    event Action<RunPhase> OnPhaseChanged;
    event Action<int> OnStationEntered;
    event Action<float> OnCountdownTick;
    event Action OnRunCompleted;
    event Action OnRunFailed;
}

// IDifficultyManager — Feature
public interface IDifficultyManager
{
    DifficultyConfig GetCurrentConfig();
    float GetDDAModifier();
    void ResetDDA();
    event Action<int, DifficultyConfig> OnConfigChanged;
}

// IFlashlightSystem — Feature
public interface IFlashlightSystem
{
    float CurrentBattery { get; }
    bool IsOn { get; }
    bool IsLowBattery { get; }
    void Toggle();
    void ForceOff();
    void AddBattery(float amount);
    event Action<bool> OnToggle;
    event Action<float> OnBatteryChanged;
    event Action OnBatteryDepleted;
}
```

### PRESENTATION Layer Interfaces

```csharp
// IPlayerHUD — Presentation
public interface IPlayerHUD
{
    void SetVisible(bool visible);
    void SetElementVisible(HUDElement element, bool visible);
    void UpdateSanityDisplay(float sanity, SanityTier tier);
    void PlayCollapseAnimation();
    void UpdateInventoryDisplay(int slotIndex, InventorySlot slot);
    void ShowCountdown(float seconds);
    void UpdateCountdown(float seconds);
    void HideCountdown();
    void ShowInteractionPrompt(string verb, string objectName);
    void HideInteractionPrompt();
    void ShowConditionWarning(string message);
    void UpdateStationDisplay(int current, int total, string stationName);
}

// IPostProcessingManager — Presentation
public interface IPostProcessingManager
{
    void RegisterSource(EffectSource source);
    void UnregisterSource(string sourceId);
    void SetChannelIntensity(string sourceId, PostProcessChannel channel, float intensity);
    void SetChannelIntensities(string sourceId, Dictionary<PostProcessChannel, float> intensities);
    float GetResolvedIntensity(PostProcessChannel channel);
    void ResetAll(float transitionDuration);
    void ResetSource(string sourceId, float transitionDuration);
}

// IAnomalyDetection — Feature
public interface IAnomalyDetection
{
    bool HasPlayerDetected(int playerId);
    bool HasPlayerDetectedDifference(int playerId, string differenceId);
    IReadOnlyList<DetectionEventData> GetPlayerDetections(int playerId);
    IReadOnlyList<DetectableDifference> GetAllDifferences();
    float GetGazeProgress(int playerId, string differenceId);
    float GetFeedbackIntensity(int playerId, string differenceId);
    event Action<DetectionEventData> OnDifferenceDetected;
}

// IPuzzleSystem — Feature
public interface IPuzzleSystem
{
    PuzzleState GetPuzzleState(string puzzleId);
    bool TrySolve(string puzzleId, object solution);
    void ResetPuzzle(string puzzleId);
    event Action<string> OnPuzzleSolved;
    event Action<string, int> OnPuzzleError; // puzzleId, consecutiveErrors
}

// IReadableItemSystem — Feature
public interface IReadableItemSystem
{
    ReadableItemData GetCurrentContent(string itemId);
    bool IsItemVisible(string itemId);
    bool HasBeenRead(string itemId);
    bool HasNoticedChange(string itemId);
    IReadOnlyList<ReadableItemData> GetAllItems();
    IReadOnlyList<ReadableItemData> GetRuleFragments();
    void MarkAsRead(string itemId);
    void RegisterListener(string itemId, Action<ReadableContentChangeType> listener);
    event Action<string> OnReadStarted;
    event Action<string> OnReadCompleted;
    event Action<string> OnChangeDiscovered;
}

// IAmbientNarrative — Feature
public interface IAmbientNarrative
{
    void PlayBroadcast(string broadcastId);
    void StopBroadcast(string broadcastId);
    void PlayAudioLog(string logId);
    void StopAudioLog(string logId);
    bool IsBroadcastPlaying(string broadcastId);
    event Action<string> OnBroadcastStarted;
    event Action<string> OnBroadcastEnded;
}

// IResourceSystem — Feature
public interface IResourceSystem
{
    bool TryUseItem(ItemData item);
    bool CanUseItem(ItemData item);
    string GetUseFailureReason(ItemData item);
    bool HasKeyForLock(string lockId);
    void ConsumeKeyForLock(string lockId);
    int GetCollectedRuleFragmentCount();
    int GetTotalRuleFragmentCount();
    int GetCollectedMapFragmentCount();
    event Action<ItemData> OnItemUsedSuccess;
    event Action<ItemData, string> OnItemUsedFail;
}

// ITeamStatusPanel — Presentation
public interface ITeamStatusPanel
{
    void SetVisible(bool visible);
    void UpdateTeammateSanity(int playerId, float sanity, SanityTier tier);
    void SetTeammateDead(int playerId);
    void SetTeammateDisconnected(int playerId);
    void SetTeammateReconnected(int playerId);
    void SetTeammateAnomaly(int playerId);
    void ClearAnomalyStatus(int playerId);
}

// INetworkManager — Foundation (see ADR-0003)
// C# events removed — all network events are EventBus struct events.
// See NetworkPlayerJoinedEvent, NetworkHostMigratedEvent, etc.
public interface INetworkManager
{
    void CreateRoom(string roomName, RoomOptions options);
    void JoinRoom(string roomName);
    void JoinRandomRoom();
    void LeaveRoom();
    PlayerInfo GetLocalPlayer();
    IReadOnlyList<PlayerInfo> GetAllPlayers();
    PlayerInfo GetPlayerById(int actorId);
    void SendRPC(string rpcName, RpcTarget target, params object[] parameters);
    bool IsHost { get; }
    bool IsConnected { get; }
    // Events via EventBus: NetworkPlayerJoinedEvent, NetworkPlayerLeftEvent,
    //   NetworkHostMigratedEvent, NetworkDisconnectedEvent, etc.
}

// ILobbyManager — Foundation
public interface ILobbyManager
{
    void CreateRoom(LobbyRoomConfig config);
    void JoinRoom(string roomName, string password = null);
    void LeaveRoom();
    void KickPlayer(int actorId);
    void CloseRoom();
    void ToggleReady();
    void ForceStart();
    bool IsInLobby { get; }
    bool IsHost { get; }
    bool IsLocalReady { get; }
    bool AreAllReady { get; }
    int OnlinePlayerCount { get; }
    int MinPlayersToStart { get; }
    IReadOnlyList<LobbyPlayerInfo> GetAllPlayers();
    LobbyPlayerInfo GetLocalPlayer();
    LobbyPlayerInfo GetPlayerById(int actorId);
    event Action OnLobbyEntered;
    event Action OnLobbyExited;
    event Action<int, bool> OnPlayerReadyChanged;
    event Action OnCountdownStarted;
    event Action OnCountdownCancelled;
    event Action OnGameStarted;
}
```

---

## ADR Audit

| ADR | Title | Status | Coverage |
|-----|-------|--------|----------|
| ADR-0001 | EventBus Implementation | Proposed | TR-GSM-003 |
| ADR-0002 | Save System File Format and Atomicity | Proposed | TR-SAVE-001 through TR-SAVE-015 |
| ADR-0003 | Photon PUN2 Integration Architecture | Proposed | TR-MULTI-001 through TR-MULTI-022, TR-LOBBY-001 through TR-LOBBY-014 |
| ADR-0004 | FMOD Integration and Bus Structure | Proposed | TR-AUDIO-001 through TR-AUDIO-015, TR-VOICE-001 through TR-VOICE-015 |
| ADR-0005 | CharacterController vs Rigidbody for Player Movement | Proposed | TR-PC-001 through TR-PC-014 |
| ADR-0006 | Multi-Scene Architecture with Addressables | Proposed | TR-SG-001 through TR-SG-015, TR-GC-012 |
| ADR-0007 | Host-Authoritative Entity AI Synchronization | Proposed | TR-entity-001 through TR-entity-025, TR-gaze-001 through TR-gaze-016 |
| ADR-0008 | Post-Processing Multi-Source Blending | Proposed | TR-post-001 through TR-post-018 |
| ADR-0009 | DDA Implementation | Proposed | TR-diff-001 through TR-diff-020 |
| ADR-0010 | Rule System Data Model and Violation Detection | Proposed | TR-rule-001 through TR-rule-018 |
| ADR-0011 | UI Toolkit vs UGUI for HUD | Proposed | TR-hud-001 through TR-hud-020 |
| ADR-0012 | Entity Visual Shader Pipeline | Proposed | TR-entity-visual-001 through TR-entity-visual-028 |
| ADR-0013 | Network Synchronization Strategy | Proposed | TR-MULTI-007 through TR-MULTI-017, TR-entity-016 through TR-entity-020 |
| ADR-0014 | EventBus Thread Safety and Performance | Proposed | TR-GSM-003 |

---

## Required ADRs

### Foundation Layer (Must have before coding starts)

1. **`/architecture-decision "EventBus Implementation"` → ADR-0001**
   Covers: TR-GSM-003 (EventBus pattern). Defines thread safety, subscriber cleanup, type-based routing vs string-based.

2. **`/architecture-decision "Save System File Format and Atomicity"` → ADR-0002**
   Covers: TR-SAVE-001 through TR-SAVE-015. Defines JSON schema, atomic write strategy, version migration chain.

3. **`/architecture-decision "Photon PUN2 Integration Architecture"` → ADR-0003**
   Covers: TR-MULTI-001 through TR-MULTI-022, TR-LOBBY-001 through TR-LOBBY-014. Defines Host authority model, RPC naming convention, Custom Properties schema.

4. **`/architecture-decision "FMOD Integration and Bus Structure"` → ADR-0004**
   Covers: TR-AUDIO-001 through TR-AUDIO-015, TR-VOICE-001 through TR-VOICE-015. Defines bus hierarchy, global parameters, snapshot strategy.

### Core Layer (Must have before system implementation)

5. **`/architecture-decision "CharacterController vs Rigidbody for Player Movement"` → ADR-0005**
   Covers: TR-PC-001 through TR-PC-014. Defines movement model, collision detection, stamina integration.

6. **`/architecture-decision "Multi-Scene Architecture with Addressables"` → ADR-0006**
   Covers: TR-SG-001 through TR-SG-015, TR-GC-012. Defines scene loading order, additive scene management, cleanup strategy.

7. **`/architecture-decision "Host-Authoritative Entity AI Synchronization"` → ADR-0007**
   Covers: TR-entity-001 through TR-entity-025, TR-gaze-001 through TR-gaze-016. Defines AI execution on Host, sync strategy, state machine synchronization.

### Feature Layer (Should have before relevant system is built)

8. **`/architecture-decision "Post-Processing Multi-Source Blending"` → ADR-0008**
   Covers: TR-post-001 through TR-post-018. Defines max-value blending, transition interpolation, URP Volume integration.

9. **`/architecture-decision "DDA (Dynamic Difficulty Adjustment) Implementation"` → ADR-0009**
   Covers: TR-diff-001 through TR-diff-020. Defines performance score formula, modifier smoothing, parameter clamping.

10. **`/architecture-decision "Rule System Data Model and Violation Detection"` → ADR-0010**
    Covers: TR-rule-001 through TR-rule-018. Defines rule state machine, progressive penalty formula, contradiction detection.

### Can defer to implementation

11. **`/architecture-decision "UI Toolkit vs UGUI for HUD"` → ADR-0011**
    Covers: TR-hud-001 through TR-hud-020. UI Toolkit is recommended for menus, but HUD performance may favor UGUI.

12. **`/architecture-decision "Entity Visual Shader Pipeline"` → ADR-0012**
    Covers: TR-entity-visual-001 through TR-entity-visual-028. Custom URP Shader Graph for watcher body/face.

### Additional ADRs recommended by TD

13. **`/architecture-decision "Network Synchronization Strategy"` → ADR-0013**
    Covers: TR-MULTI-007 through TR-MULTI-017, TR-entity-016 through TR-entity-020. Defines Custom Properties schema, RPC naming convention, sync frequency per data type, reconnection snapshot format.

14. **`/architecture-decision "EventBus Thread Safety and Performance"` → ADR-0014**
    Covers: TR-GSM-003. Defines thread safety model (main thread only vs thread-safe), struct constraint for events, subscriber cleanup on scene unload.

---

## Open Questions

| ID | Summary | Priority | Resolution Path |
|----|---------|----------|-----------------|
| QQ-001 | UI Toolkit vs UGUI for in-game HUD (performance concern at 60fps) | High | ADR-0011 |
| QQ-002 | ~~Photon PUN2 vs Fusion~~ | ~~High~~ | **RESOLVED: PUN2** — CLAUDE.md and VERSION.md explicitly specify Photon PUN2. All 34 GDDs designed against PUN2 API. |
| QQ-003 | ~~FMOD vs Wwise~~ | ~~Medium~~ | **RESOLVED: FMOD** — CLAUDE.md explicitly specifies FMOD. All audio GDDs designed against FMOD API. |
| QQ-004 | ~~Addressables vs Resources~~ | ~~Medium~~ | **RESOLVED: Addressables** — Multi-scene architecture requires runtime unloading. Resources does not support unloading. |
| QQ-005 | NavMesh runtime baking feasibility for procedural station generation (Phase 3) | Low | ADR-0007 |
| QQ-006 | Network sync strategy: Custom Properties vs RPC vs PhotonStream for different data types | High | ADR-0003 (Photon Integration) + ADR-0013 (Network Sync Strategy) |
| QQ-007 | EventBus thread safety: main thread vs network callback thread | Medium | ADR-0001 (EventBus Implementation) |

---

*This document defines the master architecture for 末班地铁 (Last Metro). All implementation must conform to the layer boundaries, module ownership, and API contracts defined herein. Changes to this document require Technical Director approval.*
