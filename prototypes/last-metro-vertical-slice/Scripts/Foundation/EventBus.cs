// VERTICAL SLICE - NOT FOR PRODUCTION
// Validation Question: Can we build a complete [enter→explore→escape] loop?
// Date: 2026-06-12
// Source: ADR-0001 (EventBus), ADR-0014 (Thread Safety)

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace LastMetro.Foundation
{
    /// <summary>
    /// Type-safe, main-thread-only static EventBus.
    /// All events must be structs (where T : struct).
    /// </summary>
    public static class EventBus
    {
        private static readonly Dictionary<Type, List<Delegate>> _subscribers = new();
        private static readonly Dictionary<Type, Delegate[]> _snapshotCache = new();
        private static readonly Dictionary<Type, int> _snapshotVersion = new();
        private static int _globalVersion;
        private static int _mainThreadId;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Initialize()
        {
            _subscribers.Clear();
            _snapshotCache.Clear();
            _snapshotVersion.Clear();
            _globalVersion = 0;
            _mainThreadId = Thread.CurrentThread.ManagedThreadId;
        }

        [Conditional("DEBUG")]
        private static void EnsureMainThread()
        {
            if (Thread.CurrentThread.ManagedThreadId != _mainThreadId)
            {
                throw new InvalidOperationException(
                    "EventBus operation called from a non-main thread. " +
                    "All EventBus calls must be made from the main thread.");
            }
        }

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

        public static void Subscribe<T>(Action<T> handler, MonoBehaviour owner) where T : struct
        {
            Subscribe<T>(handler);
            AutoUnsubscriber.Register(owner, () => Unsubscribe<T>(handler));
        }

        public static void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            EnsureMainThread();
            if (_subscribers.TryGetValue(typeof(T), out var list))
            {
                list.Remove(handler);
                _globalVersion++;
            }
        }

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
                    Debug.LogError($"EventBus: handler {snapshot[i].Method} threw {ex}");
                }
            }
        }

        public static void ClearAll()
        {
            _subscribers.Clear();
            _snapshotCache.Clear();
            _snapshotVersion.Clear();
        }
    }

    /// <summary>
    /// Auto-cleanup helper: unsubscribes registered handlers when owner MonoBehaviour is destroyed.
    /// </summary>
    public class AutoUnsubscriber : MonoBehaviour
    {
        private readonly List<Action> _cleanupActions = new();
        private static readonly Dictionary<GameObject, AutoUnsubscriber> _cache = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Init()
        {
            _cache.Clear();
        }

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
                action?.Invoke();
            _cleanupActions.Clear();
            _cache.Remove(gameObject);
        }
    }
}
