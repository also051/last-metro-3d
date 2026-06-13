// ============================================================================
// EventBus.cs — Last Metro Foundation
// ============================================================================
// Type-safe static EventBus with cached snapshot pattern for zero-allocation
// Publish. All event types must be structs (where T : struct constraint).
// Handlers execute in FIFO order. One handler's exception does not block others.
//
// Usage:
//   EventBus.Subscribe<SanityChangedEvent>(OnSanityChanged);
//   EventBus.Publish(new SanityChangedEvent(80f, SanityTier.Normal, 0));
//   EventBus.Unsubscribe<SanityChangedEvent>(OnSanityChanged);
// ============================================================================

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using UnityEngine;

namespace LastMetro.Foundation
{
    /// <summary>
    /// Type-safe static EventBus with cached snapshot pattern for zero-allocation Publish.
    /// All event types must be structs (where T : struct constraint).
    /// Handlers execute in FIFO order. One handler's exception does not block others.
    /// </summary>
    public static class EventBus
    {
        // Type-based routing: each event type T gets its own subscriber list
        private static readonly Dictionary<Type, List<Delegate>> _subscribers = new();

        // Cached snapshots per type — version-tracked to avoid per-Publish allocation
        private static readonly Dictionary<Type, Delegate[]> _snapshotCache = new();
        private static readonly Dictionary<Type, int> _snapshotVersion = new();
        private static int _globalVersion;
        private static int _mainThreadId;

        /// <summary>
        /// Initialize on Play Mode entry. SubsystemRegistration fires before domain reload
        /// completes, ensuring static state is cleared even when Enter Play Mode Options
        /// disables domain reload (Unity 2022.3 default for faster iteration).
        /// Also captures the main thread ID for thread safety checks.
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

        /// <summary>
        /// Reset all static state and capture current thread as main thread.
        /// Call from [SetUp] in EditMode tests where RuntimeInitializeOnLoadMethod
        /// does not fire. Safe to call multiple times.
        /// </summary>
        public static void ResetForTesting()
        {
            _subscribers.Clear();
            _snapshotCache.Clear();
            _snapshotVersion.Clear();
            _globalVersion = 0;
            _mainThreadId = Thread.CurrentThread.ManagedThreadId;
        }

        /// <summary>
        /// Verify we are on the main thread. Stripped in RELEASE builds via Conditional("DEBUG").
        /// </summary>
        [Conditional("DEBUG")]
        private static void EnsureMainThread()
        {
            if (Thread.CurrentThread.ManagedThreadId != _mainThreadId)
                throw new InvalidOperationException(
                    "EventBus operations must be called from the main thread. " +
                    $"Current thread: {Thread.CurrentThread.ManagedThreadId}, " +
                    $"Main thread: {_mainThreadId}");
        }

        /// <summary>
        /// Subscribe to events of type T. Handler is invoked when Publish&lt;T&gt; is called.
        /// Handlers execute in FIFO order (the order they were subscribed).
        /// </summary>
        /// <param name="handler">The callback to invoke when an event of type T is published.</param>
        /// <typeparam name="T">The event struct type to subscribe to.</typeparam>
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
        /// No manual Unsubscribe needed — AutoUnsubscriber handles it.
        /// </summary>
        /// <param name="handler">The callback to invoke when an event of type T is published.</param>
        /// <param name="owner">The MonoBehaviour whose destruction triggers automatic unsubscribe.</param>
        /// <typeparam name="T">The event struct type to subscribe to.</typeparam>
        public static void Subscribe<T>(Action<T> handler, MonoBehaviour owner) where T : struct
        {
            Subscribe<T>(handler);
            AutoUnsubscriber.Register(owner, () => Unsubscribe<T>(handler));
        }

        /// <summary>
        /// Unsubscribe a specific handler from events of type T.
        /// If the handler is not found, this is a no-op.
        /// </summary>
        /// <param name="handler">The exact delegate reference that was passed to Subscribe.</param>
        /// <typeparam name="T">The event struct type to unsubscribe from.</typeparam>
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
        /// Publish an event to all subscribers of type T.
        /// Callbacks execute in FIFO order using a cached snapshot.
        /// The snapshot is only rebuilt (ToArray) when the subscriber list has changed.
        /// One handler's exception is caught and logged — it does not block other handlers.
        /// </summary>
        /// <param name="evt">The event struct to publish.</param>
        /// <typeparam name="T">The event struct type.</typeparam>
        public static void Publish<T>(T evt) where T : struct
        {
            EnsureMainThread();
            var type = typeof(T);
            if (!_subscribers.TryGetValue(type, out var list)) return;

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
                try
                {
                    ((Action<T>)snapshot[i]).Invoke(evt);
                }
                catch (Exception ex)
                {
                    UnityEngine.Debug.LogError($"EventBus: handler {snapshot[i].Method} threw {ex}");
                }
            }
        }

        /// <summary>
        /// Clear all subscribers and cached snapshots.
        /// Called during scene teardown or game quit.
        /// </summary>
        public static void ClearAll()
        {
            EnsureMainThread();
            _subscribers.Clear();
            _snapshotCache.Clear();
            _snapshotVersion.Clear();
        }
    }
}
