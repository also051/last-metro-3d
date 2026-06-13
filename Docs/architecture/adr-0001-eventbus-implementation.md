# ADR-0001: EventBus Implementation

## Status
Accepted

## Date
2026-06-12

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 2022.3 LTS |
| **Domain** | Core / Event System |
| **Knowledge Risk** | LOW — Unity 2022.3 is within LLM training data |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`, `design/gdd/game-state-management.md` |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | Verify struct constraint prevents boxing in IL2CPP builds; verify static state clears on domain-reload-disabled Play Mode entry |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | None — Foundation layer, no upstream dependencies |
| **Enables** | ADR-0002 (Save System — subscribes to state events), ADR-0003 (Photon PUN2 — network events via EventBus), ADR-0006 (Multi-Scene — cleanup on scene unload), ADR-0014 (Thread Safety — this ADR defines the baseline model) |
| **Blocks** | All 34 system implementations — EventBus is the primary inter-system communication mechanism |
| **Ordering Note** | Must be implemented before any system that uses Subscribe/Publish. First ADR in the dependency chain. |

## Context

### Problem Statement
All 34 game systems need a decoupled communication mechanism. Systems must not reference each other's concrete types directly — this would violate the layer dependency rules (PRESENTATION → FEATURE → CORE → FOUNDATION) and create tight coupling that blocks independent testing and parallel development.

The game-state-management GDD defines a string-based EventBus (`EventBus.Subscribe("Game.StateChanged", handler)`), but the master architecture document defines a type-safe generic EventBus (`EventBus.Subscribe<T>(handler) where T : struct`). These two approaches are incompatible and must be unified.

Additionally, the GDD identifies a critical boundary case (#7): systems that fail to unsubscribe on destruction cause memory leaks. The EventBus must provide mechanisms to prevent this.

### Constraints
- Unity 2022.3 LTS uses .NET Standard 2.1 — generics, `Dictionary<T,List<T>>`, `Action<T>` are all available
- Unity is fundamentally single-threaded for MonoBehaviour lifecycle — all game logic runs on the main thread
- Photon PUN2 callbacks may arrive on background threads — these must marshal to the main thread before publishing
- The EventBus will be called every frame by multiple systems (SanitySystem, TerrorDirector, PostProcessing) — performance is critical
- IL2CPP builds will be used for the Steam release — struct constraint must prevent boxing

### Requirements
- Must support at least 20 distinct event types across 34 systems
- Must prevent subscribers from receiving events after they unsubscribe (no stale callbacks)
- Must prevent memory leaks from forgotten Unsubscribe calls
- Must handle re-entrant Publish calls (a handler publishes another event)
- Must maintain FIFO callback order for predictable behavior
- Must not allocate on the hot path (Publish with struct events = zero GC)

## Decision

Implement a **type-safe, main-thread-only, static EventBus** with the following characteristics:

### Core Design

```csharp
public static class EventBus
{
    // Type-based routing: each event type T gets its own subscriber list
    private static readonly Dictionary<Type, List<Delegate>> _subscribers = new();

    // Cached snapshots per type — version-tracked to avoid per-Publish allocation
    private static readonly Dictionary<Type, Delegate[]> _snapshotCache = new();
    private static readonly Dictionary<Type, int> _snapshotVersion = new();
    private static int _globalVersion;

    // Main thread verification
    private static int _mainThreadId;

    /// <summary>
    /// Initialize on Play Mode entry. SubsystemRegistration fires before domain reload
    /// completes, ensuring static state is cleared even when Enter Play Mode Options
    /// disables domain reload (Unity 2022.3 default for faster iteration).
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Initialize()
    {
        _subscribers.Clear();
        _snapshotCache.Clear();
        _snapshotVersion.Clear();
        _globalVersion = 0;
        _mainThreadId = Thread.CurrentThread.ManagedThreadId;
    }

    [System.Diagnostics.Conditional("DEBUG")]
    private static void EnsureMainThread()
    {
        if (Thread.CurrentThread.ManagedThreadId != _mainThreadId)
        {
            throw new InvalidOperationException(
                "EventBus operation called from a non-main thread. " +
                "All EventBus calls must be made from the main thread. " +
                "Photon callbacks must be marshalled to the main thread first.");
        }
    }

    /// <summary>
    /// Subscribe to events of type T. Handler is invoked when Publish&lt;T&gt; is called.
    /// </summary>
    public static void Subscribe<T>(Action<T> handler) where T : struct
    {
        EnsureMainThread();

        var type = typeof(T);
        if (!_subscribers.TryGetValue(type, out var list))
        {
            list = new List<Delegate>();
            _subscribers[type] = list;
        }
        list.Add(handler);
        _globalVersion++;
    }

    /// <summary>
    /// Subscribe with automatic cleanup when the owner MonoBehaviour is destroyed.
    /// </summary>
    public static void Subscribe<T>(Action<T> handler, MonoBehaviour owner) where T : struct
    {
        Subscribe<T>(handler);
        AutoUnsubscriber.Register(owner, () => Unsubscribe<T>(handler));
    }

    /// <summary>
    /// Unsubscribe a specific handler from events of type T.
    /// </summary>
    public static void Unsubscribe<T>(Action<T> handler) where T : struct
    {
        EnsureMainThread();

        if (_subscribers.TryGetValue(typeof(T), out var list))
        {
            list.Remove(handler);
            _globalVersion++;
        }
    }

    /// <summary>
    /// Publish an event to all subscribers of type T. Callbacks execute in FIFO order.
    /// Uses a cached snapshot that is only re-allocated when the subscriber list changes.
    /// </summary>
    public static void Publish<T>(T evt) where T : struct
    {
        EnsureMainThread();

        if (!_subscribers.TryGetValue(typeof(T), out var list)) return;

        var type = typeof(T);
        if (!_snapshotCache.TryGetValue(type, out var snapshot) ||
            !_snapshotVersion.TryGetValue(type, out var cachedVersion) ||
            cachedVersion != _globalVersion)
        {
            snapshot = list.ToArray();
            _snapshotCache[type] = snapshot;
            _snapshotVersion[type] = _globalVersion;
        }

        for (int i = 0; i < snapshot.Length; i++)
        {
            ((Action<T>)snapshot[i]).Invoke(evt);
        }
    }

    /// <summary>
    /// Clear all subscribers. Called during scene teardown or game quit.
    /// </summary>
    public static void ClearAll()
    {
        _subscribers.Clear();
        _snapshotCache.Clear();
        _snapshotVersion.Clear();
    }
}
```

### Auto-Unsubscriber

```csharp
/// <summary>
/// MonoBehaviour helper that automatically unsubscribes registered handlers when the owner is destroyed.
/// Prevents memory leaks from forgotten Unsubscribe calls.
/// </summary>
public class AutoUnsubscriber : MonoBehaviour
{
    private readonly List<Action> _cleanupActions = new();

    private static readonly Dictionary<GameObject, AutoUnsubscriber> _cache = new();

    /// <summary>
    /// Clear static cache on Play Mode entry. Prevents stale references when
    /// Enter Play Mode Options disables domain reload (Unity 2022.3 default).
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Initialize()
    {
        _cache.Clear();
    }

    /// <summary>
    /// Register a cleanup action to run when the owner MonoBehaviour is destroyed.
    /// </summary>
    public static void Register(MonoBehaviour owner, Action cleanup)
    {
        var go = owner.gameObject;
        if (!_cache.TryGetValue(go, out var unsub))
        {
            unsub = go.AddComponent<AutoUnsubscriber>();
            _cache[go] = unsub;
        }
        unsub._cleanupActions.Add(cleanup);
    }

    private void OnDestroy()
    {
        foreach (var action in _cleanupActions)
        {
            action?.Invoke();
        }
        _cleanupActions.Clear();
        _cache.Remove(gameObject);
    }
}
```

### Event Struct Examples

```csharp
// All events are structs — zero heap allocation, type-safe routing
public readonly struct StateChangedEvent
{
    public readonly GameState PreviousState;
    public readonly GameState NewState;

    public StateChangedEvent(GameState previous, GameState newState)
    {
        PreviousState = previous;
        NewState = newState;
    }
}

public readonly struct SanityChangedEvent
{
    public readonly float NewSanity;
    public readonly SanityTier NewTier;
    public readonly int PlayerId;

    public SanityChangedEvent(float sanity, SanityTier tier, int playerId)
    {
        NewSanity = sanity;
        NewTier = tier;
        PlayerId = playerId;
    }
}

public readonly struct AnomalySwitchCompleteEvent
{
    public readonly AnomalyState NewState;
    public readonly int StationIndex;  // int, not string — avoids heap allocation

    public AnomalySwitchCompleteEvent(AnomalyState state, int stationIndex)
    {
        NewState = state;
        StationIndex = stationIndex;
    }
}
```

### Usage Patterns

```csharp
// Subscribe with auto-cleanup (MonoBehaviour lifecycle)
public class PlayerHUD : MonoBehaviour
{
    private void OnEnable()
    {
        EventBus.Subscribe<SanityChangedEvent>(OnSanityChanged, this);
        EventBus.Subscribe<InventorySlotChangedEvent>(OnSlotChanged, this);
    }

    // No OnDestroy needed — AutoUnsubscriber handles it

    private void OnSanityChanged(SanityChangedEvent evt)
    {
        UpdateSanityDisplay(evt.NewSanity, evt.NewTier);
    }
}

// Subscribe with manual cleanup (non-MonoBehaviour or custom lifetime)
public class TerrorDirector : MonoBehaviour
{
    private Action<SanityChangedEvent> _sanityHandler;

    private void OnEnable()
    {
        _sanityHandler = OnSanityChanged;
        EventBus.Subscribe(_sanityHandler);
    }

    private void OnDisable()
    {
        EventBus.Unsubscribe(_sanityHandler);
    }
}

// Publish
public class SanitySystem : MonoBehaviour
{
    private void Update()
    {
        // ... calculate sanity ...
        EventBus.Publish(new SanityChangedEvent(_currentSanity, _currentTier, _playerId));
    }
}
```

### When to Use EventBus vs Interface Events

The architecture uses two communication patterns. Use the right one:

| Pattern | When to Use | Example |
|---------|-------------|---------|
| **EventBus.Publish\<T\>** | 1:many broadcast where publisher should not know subscribers | `SanityChangedEvent` → HUD, TerrorDirector, PostProcessing |
| **Interface event** | 1:few relationships within a module's public API | `IPlayerState.OnHPChanged` → PlayerHUD (already holds IPlayerState reference) |

**Rule of thumb**: If the consumer already holds a reference to the publisher's interface, use the interface event. If the publisher should not know who consumes the event, use EventBus.

### Exception Handling in Publish Loop

During implementation, wrap each handler invocation in try-catch to prevent one bad handler from blocking all subsequent handlers:

```csharp
for (int i = 0; i < snapshot.Length; i++)
{
    try
    {
        ((Action<T>)snapshot[i]).Invoke(evt);
    }
    catch (Exception ex)
    {
        Debug.LogError($"EventBus: handler {snapshot[i].Method} threw {ex}");
    }
}
```

### Architecture Diagram

```
┌─────────────────────────────────────────────────────┐
│                    EventBus (static)                 │
│                                                     │
│  Dictionary<Type, List<Delegate>>                   │
│  ┌──────────────────────┬──────────────────────┐    │
│  │ SanityChangedEvent   │ [HUD, TerrorDir, ...]│    │
│  │ StateChangedEvent    │ [UI, Audio, Input, ..│    │
│  │ AnomalySwitchEvent   │ [Station, Rule, ...] │    │
│  │ EntityKilledEvent    │ [Sanity, RunFlow, ..]│    │
│  └──────────────────────┴──────────────────────┘    │
│                                                     │
│  Thread: Main only                                  │
│  Ordering: FIFO                                     │
│  Cleanup: Auto (MonoBehaviour) + Manual             │
│  Allocation: Zero on Publish (cached snapshot)      │
└─────────────────────────────────────────────────────┘

Publish Flow:
  Caller (main thread)
    → Verify main thread (EnsureMainThread)
    → Lookup subscriber list by Type
    → Check cached snapshot version vs global version
    → If stale: rebuild snapshot (ToArray) and cache it
    → FIFO invoke each Action<T> from cached snapshot
    → Return (zero allocation when subscriber list is unchanged)
```

### Key Interfaces

```csharp
// Public API — the only interfaces external systems touch
public static class EventBus
{
    // Subscribe with manual cleanup
    public static void Subscribe<T>(Action<T> handler) where T : struct;

    // Subscribe with automatic cleanup on MonoBehaviour destruction
    public static void Subscribe<T>(Action<T> handler, MonoBehaviour owner) where T : struct;

    // Unsubscribe a specific handler
    public static void Unsubscribe<T>(Action<T> handler) where T : struct;

    // Publish event to all subscribers
    public static void Publish<T>(T evt) where T : struct;

    // Clear all subscribers (scene teardown, game quit)
    public static void ClearAll();
}

// Event contract — all events must be structs
// Convention: readonly struct, PascalCase name ending in "Event"
// Convention: namespace LastMetro.Events
```

## Alternatives Considered

### Alternative 1: String-Based EventBus
- **Description**: Routes events by string name (`EventBus.Subscribe("Game.StateChanged", handler)`). Handler signature is `Action<object>`.
- **Pros**: Very flexible, easy to add new events without code changes, runtime registration from data
- **Cons**: No compile-time type checking (typos cause silent failures), boxing of value types (GC pressure), requires casting in every handler, runtime type errors
- **Rejection Reason**: The architecture document already committed to type-safe interfaces. String-based routing contradicts the "Event-Driven Decoupling" principle which requires compile-time guarantees. The GDD's string-based example was a simplification, not a design decision.

### Alternative 2: C# Events / Delegates on Each System
- **Description**: Each system declares its own `public event Action<SomeType> OnSomething` and other systems subscribe directly.
- **Pros**: No central dependency, type-safe, familiar C# pattern
- **Cons**: Requires systems to hold references to each other (violates layer boundaries), harder to debug event flow, no central place to inspect all active subscriptions
- **Rejection Reason**: Violates the cross-layer dependency rules. A PRESENTATION system would need a direct reference to a FEATURE system to subscribe to its events. The EventBus provides a neutral ground where neither side knows about the other.

### Alternative 3: Reactive Extensions (UniRx)
- **Description**: Use the UniRx library for reactive event streams with LINQ-style operators.
- **Pros**: Powerful composition, built-in throttling/debounce, well-tested
- **Cons**: Third-party dependency, learning curve, heavy allocation for simple events, not needed for our use case
- **Rejection Reason**: Over-engineering. Our event flows are simple pub/sub patterns. UniRx's power (stream composition, backpressure) adds complexity without proportional benefit. We'd use <5% of its capabilities.

## Consequences

### Positive
- **Zero-allocation hot path**: Cached snapshot pattern means Publish allocates only when the subscriber list changes (subscribe/unsubscribe), not on every call. When stable, Publish is fully zero-allocation.
- **Compile-time safety**: `where T : struct` prevents passing reference types; type inference catches wrong event types at compile time
- **Automatic cleanup**: `Subscribe<T>(handler, this)` pattern eliminates the #1 source of EventBus memory leaks
- **Debuggable**: Type-based routing means you can inspect `EventBus._subscribers` in the debugger to see all active subscriptions
- **Layer-safe**: No system needs a reference to another system; all subscribe to the same static EventBus
- **Domain-reload safe**: `SubsystemRegistration` clears all static state on Play Mode entry, preventing stale delegate bugs in the Editor

### Negative
- **Main thread only**: Photon callbacks must marshal to main thread before publishing. This adds a frame of latency for network events (~16ms at 60fps)
- **No priority system**: All subscribers for a given event type execute in FIFO order. If system A must process before system B, initialization order must be correct
- **Snapshot memory**: Cached snapshots hold references to delegate arrays. Each event type's snapshot persists until next subscribe/unsubscribe or ClearAll. Negligible at our scale (~20 event types)
- **Debug visibility**: Unlike UnityEvents in the Inspector, this EventBus is invisible in the editor. Debug tooling must be built separately

### Risks
- **Subscriber list grows unbounded**: If systems subscribe but never unsubscribe (and don't use auto-cleanup), lists grow over time
  - *Mitigation*: AutoUnsubscriber + editor debug tooling to visualize active subscriptions
- **Re-entrant Publish**: A handler that publishes another event could cause unexpected ordering
  - *Mitigation*: Cached snapshot ensures the original list is iterated even if new subscribers are added mid-publish
- **Thread safety violations**: If a Photon callback calls Publish from a background thread, `EnsureMainThread()` throws `InvalidOperationException` in DEBUG builds. In RELEASE builds, the check is stripped — background thread calls would silently corrupt data.
  - *Mitigation*: Standard PUN2 callbacks (`OnPhotonSerializeView`, `IPunCallbacks`) are already dispatched on the main thread by Unity's synchronization context. Raw `PhotonPeer.Listener` or Photon Voice callbacks may be background-thread — must marshal via `UnityMainThreadDispatcher`. ADR-0003 (Photon Integration) defines this boundary.
- **Struct size bloat**: Large struct events (>64 bytes) copied on each Publish could hurt performance
  - *Mitigation*: Convention: keep event structs under 32 bytes. For large data, pass a reference to a pooled object
- **String fields in event structs**: Reference type fields (like `string`) inside struct events still allocate on the heap if newly constructed
  - *Mitigation*: Convention: use `int` or `enum` IDs in event structs. If strings are unavoidable, reuse cached string references

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| game-state-management.md | Event-driven FSM with `EventBus.Subscribe/Unsubscribe/Publish` | Direct implementation of the event communication interface |
| game-state-management.md | #7 Memory leak prevention — systems must unsubscribe on destroy | AutoUnsubscriber provides automatic cleanup for MonoBehaviour owners |
| game-state-management.md | #1 Re-entrant protection during state transitions | Snapshot pattern ensures mid-publish modifications don't corrupt iteration |
| All 34 systems | Cross-system communication without direct references | Static EventBus with type-based routing eliminates compile-time coupling |
| architecture.md | Event-Driven Decoupling principle | Fully satisfies the principle: no system references another's concrete type |
| architecture.md | EventBus in FOUNDATION layer with `Subscribe<T>`, `Unsubscribe<T>`, `Publish<T>` | Direct match to the API defined in the architecture document |

## Performance Implications
- **CPU**: ~0.001ms per Publish call (dictionary lookup + cached array iteration). 100 Publish calls/frame = ~0.1ms — well within the 16.6ms budget
- **Memory**: Each event type adds ~100 bytes to the dictionary. Cached snapshot adds ~1KB per event type (allocated once, reused until subscriber list changes). Total: ~20KB for 20 event types
- **Load Time**: Negligible — static initialization at first use
- **Network**: None — EventBus is local-only. Network events are a separate concern (ADR-0003)

## Migration Plan
1. Create `Assets/_Project/Scripts/Foundation/EventBus.cs` — the static class
2. Create `Assets/_Project/Scripts/Foundation/AutoUnsubscriber.cs` — the MonoBehaviour helper
3. Create `Assets/_Project/Scripts/Events/` directory — all event structs
4. Migrate game-state-management.md's `GameEvents` string constants to struct events
5. Update all systems that use string-based events to use type-safe structs

## Validation Criteria
- [ ] All 34 systems can subscribe/publish without compile errors
- [ ] Zero GC allocations on Publish when subscriber list is stable (profile with Unity Profiler — verify no ToArray calls when version unchanged)
- [ ] AutoUnsubscriber correctly cleans up when a MonoBehaviour is destroyed (unit test)
- [ ] Re-entrant Publish doesn't cause infinite loops or missed callbacks (unit test)
- [ ] `EnsureMainThread()` throws `InvalidOperationException` in DEBUG builds when called from background thread (unit test)
- [ ] FIFO ordering is maintained with 10+ subscribers (unit test)
- [ ] `ClearAll()` correctly removes all subscribers and cached snapshots (unit test)
- [ ] Static state is cleared on Play Mode entry with domain reload disabled (manual test in Editor)
- [ ] Cached snapshot is rebuilt only when subscriber list changes (profile: subscribe once, Publish 1000 times, verify single ToArray call)

## Related Decisions
- ADR-0014 (EventBus Thread Safety) — extends this ADR with detailed thread safety analysis
- ADR-0003 (Photon PUN2 Integration) — defines how network callbacks marshal to main thread before EventBus.Publish
- ADR-0006 (Multi-Scene Architecture) — defines when ClearAll() is called during scene transitions
