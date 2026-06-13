# ADR-0004: FMOD Integration and Bus Structure

## Status
Accepted

## Date
2026-06-12

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 2022.3 LTS |
| **Domain** | Audio |
| **Knowledge Risk** | LOW — FMOD Unity integration is well-documented |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`, `design/gdd/audio-management.md` |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | Verify FMOD Unity integration package version compatibility with Unity 2022.3 |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (EventBus — audio events use EventBus struct pattern) |
| **Enables** | TerrorDirector, AmbientNarrative, SanitySystem audio integration |
| **Blocks** | AudioManager implementation, TerrorDirector audio parameter control |
| **Ordering Note** | ADR-0001 must be Accepted before this ADR (audio events bridge to EventBus) |

## Context

### Problem Statement
The audio management system is the foundation for 50% of the horror experience. FMOD provides dynamic mixing, spatial audio, snapshot-based mixing, and global parameter control that Unity's built-in audio cannot match. This ADR formalizes the FMOD bus hierarchy, global parameters for TerrorDirector integration, snapshot strategy for game state mixing, spatial audio configuration, and the priority system for concurrent sound management.

The audio-management GDD defines a comprehensive bus hierarchy (Master → BGM/Ambience/SFX/UI/Voice), five global parameters (TensionLevel, AnomalyIntensity, SanityLevel, EntityProximity, GamePhase), and five snapshots for different game states. This ADR codifies these as the FMOD integration architecture.

### Constraints
- FMOD requires a separate Unity integration package (FMOD for Unity)
- FMOD Studio project is authored separately — this ADR covers runtime integration only
- Photon Voice 2 runs independently from FMOD — the Voice bus exists only for volume control routing
- TerrorDirector updates audio parameters at 10Hz (every 100ms) — the FMOD parameter API must be low-latency
- 3D audio uses FMOD's built-in spatialization — no custom HRTF needed

### Requirements
- Must support bus-level volume control for settings UI
- Must support global parameter control from TerrorDirector (10Hz)
- Must support snapshot-based mixing for game state transitions
- Must support 3D spatial audio with distance attenuation and occlusion
- Must handle priority-based concurrent sound management (max 32 3D SFX)
- Must integrate with EventBus for game-state-driven audio changes

## Decision

Integrate FMOD through an **AudioManager facade** that provides a clean C# API over FMOD's runtime, with bus hierarchy, global parameters, snapshots, and spatial audio as defined in the GDD.

### Bus Hierarchy

```
Master
├── BGM          — Background music (emotional baseline, tension)
├── Ambience     — Environmental audio (spatial presence, area identity)
├── SFX          — Sound effects (event feedback, jump scares)
│   ├── SFX_3D   — 3D spatialized SFX (footsteps, doors, entities)
│   └── SFX_2D   — 2D non-spatialized SFX (UI feedback, global effects)
├── UI           — UI sounds (menus, pickup, system notifications)
└── Voice        — Voice chat (Photon Voice 2 output, volume routing only)
```

```csharp
public class AudioManager : MonoBehaviour, IAudioManager
{
    private FMOD.Studio.Bus _masterBus;
    private FMOD.Studio.Bus _bgmBus;
    private FMOD.Studio.Bus _ambienceBus;
    private FMOD.Studio.Bus _sfxBus;
    private FMOD.Studio.Bus _sfx3DBus;
    private FMOD.Studio.Bus _sfx2DBus;
    private FMOD.Studio.Bus _uiBus;
    private FMOD.Studio.Bus _voiceBus;

    private void InitializeBuses()
    {
        _masterBus = RuntimeManager.GetBus("bus:/");
        _bgmBus = RuntimeManager.GetBus("bus:/BGM");
        _ambienceBus = RuntimeManager.GetBus("bus:/Ambience");
        _sfxBus = RuntimeManager.GetBus("bus:/SFX");
        _sfx3DBus = RuntimeManager.GetBus("bus:/SFX/SFX_3D");
        _sfx2DBus = RuntimeManager.GetBus("bus:/SFX/SFX_2D");
        _uiBus = RuntimeManager.GetBus("bus:/UI");
        _voiceBus = RuntimeManager.GetBus("bus:/Voice");
    }
}
```

### Global Parameters (TerrorDirector Integration)

TerrorDirector calls `IAudioManager.SetGlobalParameter` directly at 10Hz. No EventBus indirection — this is a high-frequency, low-latency call that benefits from direct interface invocation.

```csharp
// FMOD Global Parameters — set by TerrorDirector
public static class AudioParameters
{
    public const string TensionLevel = "TensionLevel";       // 0.0–1.0
    public const string AnomalyIntensity = "AnomalyIntensity"; // 0.0–1.0
    public const string SanityLevel = "SanityLevel";         // 0.0–1.0 (1=normal, 0=collapsed)
    public const string EntityProximity = "EntityProximity";   // 0.0–1.0
    public const string GamePhase = "GamePhase";             // 0–4 (int)
}

// TerrorDirector usage (direct call, no EventBus)
public class TerrorDirector : MonoBehaviour
{
    private IAudioManager _audio;

    private void UpdateTension()
    {
        float tension = CalculateTension();
        _audio.SetGlobalParameter(AudioParameters.TensionLevel, tension);
    }
}
```

### Snapshot Strategy

Snapshots control overall mixing balance per game state. Transitions use fade times for smooth changes.

```csharp
public static class AudioSnapshots
{
    public const string Exploration = "snapshot:/exploration";  // Normal play
    public const string Tension = "snapshot:/tension";         // High tension
    public const string Chase = "snapshot:/chase";             // Entity pursuit
    public const string SanityLow = "snapshot:/sanity_low";    // Low sanity distortion
    public const string Silence = "snapshot:/silence";         // Active silence
    public const string Menu = "snapshot:/menu";               // Main menu
    public const string GameOver = "snapshot:/gameover";       // Game over
}

// Game state → snapshot mapping (subscribes to EventBus)
public class AudioGameStateHandler : MonoBehaviour
{
    private void OnEnable()
    {
        EventBus.Subscribe<NetworkGameStateChangedEvent>(OnGameStateChanged, this);
    }

    private void OnGameStateChanged(NetworkGameStateChangedEvent evt)
    {
        switch (evt.NewState)
        {
            case GameState.MainMenu:
                AudioManager.Instance.SetSnapshot(AudioSnapshots.Menu, 1.0f);
                break;
            case GameState.Playing:
                AudioManager.Instance.SetSnapshot(AudioSnapshots.Exploration, 2.0f);
                break;
            case GameState.Paused:
                AudioManager.Instance.PauseAll();
                break;
            case GameState.GameOver:
                AudioManager.Instance.SetSnapshot(AudioSnapshots.GameOver, 1.0f);
                break;
        }
    }
}
```

### Spatial Audio Configuration

FMOD's built-in 3D spatialization with default attenuation. Occlusion via FMOD's built-in system.

**Occlusion setup requirements** (FMOD Studio side):
- `FMODUnity.Listener` component attached to player camera/head
- `FMODUnity.StudioEventEmitter` components on 3D sound sources with occlusion enabled
- FMOD Studio geometry objects representing occluding surfaces (walls, floors)
- Per-event occlusion configuration in FMOD Studio (Obstruction/Occlusion behavior)

```csharp
// Spatial audio defaults (configured in FMOD Studio, overridden at runtime if needed)
public static class SpatialAudioConfig
{
    public const float MinDistance = 1.0f;    // No attenuation within this range
    public const float MaxDistance = 50.0f;   // Silent beyond this range
    public const string Attenuation = "Inverse"; // Natural inverse distance falloff
}
```

### Priority System

When concurrent sounds exceed limits, priority-based eviction ensures critical sounds survive.

```csharp
public enum AudioPriority : int
{
    Critical = 0,    // Anomaly switch, entity attack, player damage
    High = 32,       // Doors, item drops, broadcasts
    Medium = 64,     // Footsteps, ambient decoration
    Low = 96,        // Background hum, distant decoration
    Lowest = 128     // Negligible ambient details
}

// Eviction score: lower = keep, higher = evict first
// Score = Priority * 1000 + Distance * 10 + Age
```

### EventBus Audio Events

Low-frequency audio state changes publish EventBus struct events for UI and other systems.

```csharp
public readonly struct AudioAmbienceChangedEvent
{
    public readonly string EventPath;
    public readonly float FadeDuration;
    public AudioAmbienceChangedEvent(string path, float duration)
    {
        EventPath = path;
        FadeDuration = duration;
    }
}

public readonly struct AudioSnapshotChangedEvent
{
    public readonly string SnapshotPath;
    public readonly float FadeTime;
    public AudioSnapshotChangedEvent(string path, float fadeTime)
    {
        SnapshotPath = path;
        FadeTime = fadeTime;
    }
}
```

### Architecture Diagram

```
┌─────────────────────────────────────────────────────────────┐
│                    Game Systems                              │
│  TerrorDirector (10Hz SetGlobalParameter)                    │
│  AnomalySwitching (Play2D on switch)                         │
│  SanitySystem (SanityLevel parameter)                        │
│  AmbientNarrative (Play3D for broadcasts)                    │
│  EntitySystem (EntityProximity parameter)                    │
└─────────────────────────┬───────────────────────────────────┘
                          │ IAudioManager (direct calls)
                          │ EventBus (low-frequency events)
┌─────────────────────────▼───────────────────────────────────┐
│                    AudioManager                              │
│                                                             │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐      │
│  │ BusManager   │  │ ParameterCtrl│  │ SnapshotCtrl │      │
│  │ (8 buses)    │  │ (5 params)   │  │ (7 snaps)   │      │
│  └──────────────┘  └──────────────┘  └──────────────┘      │
│                                                             │
│  ┌──────────────┐  ┌──────────────┐                        │
│  │ PriorityMgr  │  │ SpatialAudio │                        │
│  │ (eviction)   │  │ (occlusion)  │                        │
│  └──────────────┘  └──────────────┘                        │
└─────────────────────────┬───────────────────────────────────┘
                          │
┌─────────────────────────▼───────────────────────────────────┐
│                    FMOD Runtime                              │
│  FMOD.Studio.System, Bus, EventInstance, Snapshot           │
│  Built-in 3D spatialization, Occlusion                      │
└─────────────────────────────────────────────────────────────┘
```

### Key Interfaces

```csharp
public interface IAudioManager
{
    // Playback
    void Play2D(string eventPath);
    void Play3D(string eventPath, Vector3 position);
    void Play3DAttached(string eventPath, GameObject target);

    // Mixing
    void SetGlobalParameter(string name, float value);
    void SetSnapshot(string snapshotPath, float fadeTime);

    // Ambience
    void FadeInAmbience(string eventPath, float duration);
    void FadeOutAmbience(float duration);
    void CrossfadeAmbience(string newEventPath, float duration);

    // Volume
    void SetVolume(string busName, float volume);
    float GetVolume(string busName);

    // Control
    void PauseAll();
    void ResumeAll();
    void StopAll(float fadeTime);

    // Query
    bool IsPlaying(string eventPath);
}
```

## Alternatives Considered

### Alternative 1: Wwise
- **Description**: Audiokinetic's Wwise audio middleware
- **Pros**: More powerful profiling, better adaptive music, larger community
- **Cons**: GDDs designed against FMOD API, team familiarity with FMOD, licensing cost
- **Rejection Reason**: CLAUDE.md specifies FMOD. All audio GDDs designed against FMOD API.

### Alternative 2: Unity Audio
- **Description**: Unity's built-in AudioSource/AudioMixer system
- **Pros**: No external dependency, built-in to Unity
- **Cons**: No global parameters, limited snapshot support, no built-in occlusion, poor 3D spatialization
- **Rejection Reason**: TerrorDirector requires real-time parameter control across all audio sources. Unity Audio's AudioMixer cannot achieve this without significant custom code.

### Alternative 3: EventBus for TerrorDirector Parameters
- **Description**: TerrorDirector publishes EventBus events, AudioManager subscribes and sets FMOD parameters
- **Pros**: Decoupled, consistent with architecture pattern
- **Cons**: EventBus overhead at 10Hz (100 calls/frame for 5 parameters), unnecessary indirection for a direct API call
- **Rejection Reason**: TerrorDirector → AudioManager is a direct, high-frequency, 1:1 relationship. EventBus is designed for 1:many broadcasts. Using EventBus here would add latency and allocation without benefit. Direct `IAudioManager.SetGlobalParameter` is the correct pattern.

## Consequences

### Positive
- **Dynamic mixing**: FMOD snapshots enable smooth, parameter-driven mixing transitions without code changes
- **Spatial audio**: Built-in 3D spatialization with occlusion creates immersive horror soundscape
- **TerrorDirector integration**: Direct parameter control at 10Hz enables real-time tension manipulation
- **Priority management**: Automatic eviction ensures critical sounds (entity attacks, anomaly switches) are never dropped
- **Bus-level control**: Settings UI can adjust per-bus volumes independently

### Negative
- **FMOD dependency**: Requires FMOD Unity integration package and FMOD Studio project. Build pipeline must include FMOD banks.
- **Separate authoring**: Audio designers must use FMOD Studio, not Unity's Inspector. Adds tooling complexity.
- **Voice bus complexity**: Voice bus exists for volume control only — Photon Voice 2 handles actual voice mixing. Two separate audio pipelines.
- **Thread model**: All `IAudioManager` calls must happen on Unity's main thread. FMOD's internal mixer runs on its own thread, but the API (GetBus, SetParameter, PlayOneShot, etc.) must be called from the main thread. This is consistent with ADR-0001's main-thread EventBus model.
- **Memory budget**: FMOD banks estimated at 50-100MB against the architecture's 2.2GB total budget (~2-4.5%). Final allocation depends on audio content authored in FMOD Studio.

### Risks
- **FMOD bank loading**: FMOD banks must be loaded before audio can play. Large banks increase load time.
  - *Mitigation*: Essential banks (Master, BGM, SFX_2D, UI) loaded synchronously at boot (step 3 in initialization sequence). Large banks (Ambience, SFX_3D with 3D assets) loaded async before entering Playing state. Streaming banks for music loaded on-demand per station.
- **Parameter desync**: If TerrorDirector sets parameters but FMOD events aren't playing, parameters have no effect.
  - *Mitigation*: FMOD silently ignores parameters on non-playing events. No crash, just no effect.
- **Occlusion performance**: FMOD's built-in occlusion uses raycasts. With many sound sources, this can be expensive.
  - *Mitigation*: Limit occlusion checks to nearby sources. Use FMOD's built-in LOD for distant sources.
- **EaseInOut fade curve**: FMOD's built-in snapshot fades use linear curves. The GDD specifies EaseInOut (smoothstep) for a more natural feel.
  - *Mitigation*: Implement custom smoothstep interpolation in `FadeInAmbience`/`FadeOutAmbience`/`CrossfadeAmbience` using coroutines or `AnimationCurve`. Don't rely on FMOD's built-in fade.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| audio-management.md | Bus hierarchy (Master → BGM/Ambience/SFX/UI/Voice) | `InitializeBuses()` with exact hierarchy |
| audio-management.md | Global parameters (TensionLevel, AnomalyIntensity, etc.) | `AudioParameters` constants, `SetGlobalParameter` API |
| audio-management.md | Snapshot mixing (exploration, tension, chase, etc.) | `AudioSnapshots` constants, `SetSnapshot` API |
| audio-management.md | 3D spatial audio with distance attenuation | FMOD built-in spatialization, `Play3D`/`Play3DAttached` |
| audio-management.md | Occlusion (built-in FMOD) | FMOD Studio Occlusion system |
| audio-management.md | Priority-based eviction (max 32 3D SFX) | `AudioPriority` enum, score-based eviction |
| audio-management.md | Fade in/out with EaseInOut curve | `FadeInAmbience`/`FadeOutAmbience`/`CrossfadeAmbience` |
| audio-management.md | EventBus integration for game state | `AudioGameStateHandler` subscribes to `NetworkGameStateChangedEvent` |
| terror-director.md | 10Hz parameter control | Direct `IAudioManager.SetGlobalParameter` calls |
| architecture.md | IAudioManager interface | Direct match with GDD interface |

## Performance Implications
- **CPU**: FMOD internal mixing ~0.5ms/frame. 3D spatialization for 32 sources ~0.2ms. Total <1ms.
- **Memory**: FMOD banks ~50-100MB (depends on audio content). Runtime instances ~10MB.
- **Load Time**: Initial bank load ~2-5s. Async loading can defer non-essential banks.
- **Network**: None — audio is local-only.

## Migration Plan
1. Install FMOD for Unity integration package
2. Create FMOD Studio project with bus hierarchy and parameters
3. Create `Assets/_Project/Scripts/Foundation/AudioManager.cs`
4. Create `Assets/_Project/Scripts/Foundation/AudioGameStateHandler.cs`
5. Create `Assets/_Project/Scripts/Events/AudioEvents.cs`
6. Configure FMOD banks in build settings

## Validation Criteria
- [ ] Bus hierarchy matches GDD (8 buses including Master and parent SFX, correct parent-child)
- [ ] Global parameters settable at 10Hz without frame drops (profile with FMOD Profiler)
- [ ] Snapshots transition smoothly with fade times (manual test: trigger game state changes)
- [ ] 3D audio spatialization works with distance attenuation (manual test: walk away from sound source)
- [ ] Occlusion reduces volume through walls (manual test: play sound behind wall)
- [ ] Priority eviction keeps critical sounds when >32 concurrent (stress test: spawn 40 sounds)
- [ ] EventBus integration: game state change triggers correct snapshot (unit test)
- [ ] Volume settings per-bus work correctly (manual test: adjust each slider)
- [ ] PauseAll/ResumeAll correctly pauses/resumes all FMOD events (manual test)
- [ ] No FMOD memory leaks after 10 scene transitions (memory profiling)

## Related Decisions
- ADR-0001 (EventBus) — audio events use EventBus struct pattern
- ADR-0003 (Photon PUN2) — voice bus routes Photon Voice 2 output for volume control
