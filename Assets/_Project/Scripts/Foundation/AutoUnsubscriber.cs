// ============================================================================
// AutoUnsubscriber.cs — Last Metro Foundation
// ============================================================================
// MonoBehaviour helper that automatically unsubscribes registered handlers
// when the owner GameObject is destroyed. Prevents memory leaks from
// forgotten Unsubscribe calls.
//
// Usage:
//   EventBus.Subscribe<SanityChangedEvent>(OnSanityChanged, this);
//   // No OnDestroy needed — AutoUnsubscriber handles cleanup
// ============================================================================

using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastMetro.Foundation
{
    /// <summary>
    /// MonoBehaviour helper that automatically unsubscribes registered handlers
    /// when the owner GameObject is destroyed. One instance per GameObject.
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
        /// Creates one AutoUnsubscriber component per GameObject (reuses if exists).
        /// </summary>
        /// <param name="owner">The MonoBehaviour whose lifecycle controls cleanup.</param>
        /// <param name="cleanup">The action to execute on destroy (typically an Unsubscribe call).</param>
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
}
