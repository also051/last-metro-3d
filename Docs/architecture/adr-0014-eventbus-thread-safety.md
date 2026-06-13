# ADR-0014: EventBus Thread Safety and Performance

## Status
Accepted

## Date
2026-06-12

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 2022.3 LTS |
| **Domain** | Core / Event System |
| **Knowledge Risk** | LOW — Unity threading model is well-documented |
| **References Consulted** | `docs/architecture/adr-0001-eventbus-implementation.md` |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | Verify struct constraint prevents boxing in IL2CPP builds; verify domain-reload behavior in Editor |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (EventBus — baseline implementation) |
| **Enables** | All 34 system implementations (EventBus is primary communication) |
| **Blocks** | Thread safety guarantees for all EventBus users |
| **Ordering Note** | ADR-0001 must be Accepted first; this ADR extends its thread safety and performance contracts |

## Context

ADR-0001 defines the EventBus baseline: type-safe generic static class, `where T : struct` constraint, cached snapshot, main-thread-only. This ADR formally documents the thread safety model, performance characteristics, and edge cases that all EventBus consumers must understand.

The key concerns:
1. Unity is single-threaded for MonoBehaviour lifecycle — but Photon Voice and background tasks may call from other threads
2. EventBus must reject background thread calls with a clear error
3. Performance must be predictable — Publish latency must be negligible
4. Domain reload in Editor must not leak state

---

## Decision 1: Thread Safety Model — Main Thread Only

**EventBus is NOT thread-safe. All operations (Subscribe, Unsubscribe, Publish) MUST happen on the main thread.**

```csharp
[Conditional("DEBUG")]
private static void EnsureMainThread()
{
    if (Thread.CurrentThread.ManagedThreadId != _mainThreadId)
        throw new InvalidOperationException(
            "EventBus operations must be called from the main thread. " +
            $"Current thread: {Thread.CurrentThread.ManagedThreadId}, " +
            $"Main thread: {_mainThreadId}");
}
```

**Why main-thread-only**:
- Unity's MonoBehaviour lifecycle is single-threaded
- PUN2 standard callbacks (`OnPhotonSerializeView`, `OnJoinedRoom`, etc.) run on the main thread
- Thread-safe EventBus would require locks, adding contention on every Publish
- The `EnsureMainThread()` check is `[Conditional("DEBUG")]` — stripped in release builds for zero overhead

**Exception**: Photon Voice 2 runs audio processing on a background thread. It must NOT call EventBus. Voice events are marshaled to the main thread by Photon Voice's own callback system.

---

## Decision 2: Cached Snapshot for Zero-Allocation Publish

ADR-0001 defines the cached snapshot pattern. This ADR formalizes the contract:

```csharp
private static Dictionary<Type, List<Delegate>> _subscribers = new();
private static Dictionary<Type, Delegate[]> _snapshotCache = new();
private static int _globalVersion = 0;

public static void Subscribe<T>(Action<T> handler) where T : struct
{
    EnsureMainThread();
    var type = typeof(T);
    if (!_subscribers.ContainsKey(type))
        _subscribers[type] = new List<Delegate>();
    _subscribers[type].Add(handler);
    _globalVersion++; // Invalidate snapshot cache
}

public static void Publish<T>(T evt) where T : struct
{
    EnsureMainThread();
    var type = typeof(T);

    // Get or rebuild snapshot
    if (!_snapshotCache.TryGetValue(type, out var snapshot) || _snapshotCacheVersion[type] != _globalVersion)
    {
        snapshot = _subscribers.TryGetValue(type, out var list) ? list.ToArray() : Array.Empty<Delegate>();
        _snapshotCache[type] = snapshot;
        _snapshotCacheVersion[type] = _globalVersion;
    }

    // Invoke from snapshot (safe against mid-iteration modification)
    for (int i = 0; i < snapshot.Length; i++)
        ((Action<T>)snapshot[i])?.Invoke(evt);
}
```

**Key properties**:
- `Publish` allocates zero GC memory (reads cached array)
- Snapshot is rebuilt only when `Subscribe`/`Unsubscribe` changes the subscriber list
- Mid-iteration modification is safe (snapshot is a copy)

---

## Decision 3: Event Ordering — FIFO per Type

Events are delivered in subscription order (FIFO) for each event type:

```
Subscribe(A1), Subscribe(A2), Subscribe(A3)
Publish(A) → A1, A2, A3 (in order)
```

**Cross-type ordering**: No guarantee. If you Publish(A) then Publish(B), subscribers of B may execute before subscribers of A if B's snapshot was cached. This is acceptable — EventBus is not a message queue with global ordering.

---

## Decision 4: Domain Reload Safety

Unity's domain reload (entering/exiting Play Mode in Editor) resets static fields. ADR-0001 defines `SubsystemRegistration` to clear EventBus state. This ADR formalizes:

```csharp
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
private static void ClearAll()
{
    _subscribers.Clear();
    _snapshotCache.Clear();
    _snapshotCacheVersion.Clear();
    _globalVersion = 0;
}
```

**Editor behavior**: When "Enter Play Mode Settings" has "Domain Reload" disabled, `SubsystemRegistration` still fires, clearing stale state. This is verified by ADR-0001's engine specialist review.

---

## Decision 5: Performance Budget

| Operation | Budget | Notes |
|-----------|--------|-------|
| Subscribe | < 0.01ms | List.Add + version increment |
| Unsubscribe | < 0.01ms | List.Remove + version increment |
| Publish (cached) | < 0.001ms | Array iteration, no allocation |
| Publish (cache miss) | < 0.01ms | ToArray + iteration |
| Publish 100 events/frame | < 0.1ms | 100 × 0.001ms |

**Benchmark**: With 10 subscribers per event type, 100 Publish calls per frame ≈ 0.1ms. Well within the 16.6ms frame budget.

---

## Decision 6: Struct Constraint Enforcement

All events must be `struct` (value types). This prevents:
- Heap allocation per event (structs are stack-allocated)
- Null reference exceptions (structs can't be null)
- Reference sharing bugs (structs are copied on pass)

```csharp
// Correct:
public struct SanityChangedEvent { public float Amount; public string Source; }
EventBus.Publish(new SanityChangedEvent { Amount = -10f, Source = "entity" });

// Incorrect (won't compile):
public class SanityChangedClass { public float Amount; }
EventBus.Publish(new SanityChangedClass()); // Error: T must be a struct
```

**String fields**: Strings are reference types but allowed in struct events. They should be cached constants (`const string`) or interned strings, not dynamically allocated.

---

## Consequences

### Positive
- Zero-allocation Publish path — no GC pressure from EventBus
- Main-thread-only model avoids all locking complexity
- Domain reload safety prevents Editor iteration bugs
- FIFO ordering per type provides predictable behavior
- Struct constraint prevents common null/sharing bugs

### Negative
- No cross-thread EventBus — background tasks must marshal to main thread
- No global event ordering — cross-type order is undefined
- Struct events can't be polymorphic (no inheritance)

### Risks
| Risk | Severity | Likelihood | Mitigation |
|------|----------|------------|------------|
| Background thread calls EventBus | High | Low (PUN2 is main-thread) | EnsureMainThread() throws in DEBUG |
| Struct event too large (> 128 bytes) | Medium | Low | Keep events small; use IDs not full data |
| Domain reload leaks subscribers | High | Low (SubsystemRegistration) | Verified by ADR-0001 engine specialist |

---

## Implementation Requirements

1. `EventBus` — static class: Subscribe, Unsubscribe, Publish, ClearAll
2. `AutoUnsubscriber` — MonoBehaviour: auto-cleanup on Destroy
3. `SubsystemRegistration` — domain reload handler

## References

- `docs/architecture/adr-0001-eventbus-implementation.md` — Full implementation details, cached snapshot, AutoUnsubscriber
