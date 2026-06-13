// ============================================================================
// HostAuthorityGuard.cs — Last Metro Foundation
// ============================================================================
// Enforces Host-authoritative model for multiplayer state mutations.
// All game state mutations must go through this guard:
//   - ExecuteOnHost: action runs only on Host, blocked on Client
//   - RequestFromClient: Client sends RPC to Host for validation
//   - BroadcastFromHost: Host broadcasts RPC to all, blocked on Client
//
// Uses INetworkAdapter for testability (no direct PUN2 dependency).
//
// ADR-0003: Host Authority Enforcement.
// ============================================================================

using UnityEngine;

namespace LastMetro.Network
{
    /// <summary>
    /// Enforces Host-authoritative model.
    /// All game state mutations must go through this guard.
    /// </summary>
    public static class HostAuthorityGuard
    {
        /// <summary>
        /// Execute action only on Host. Logs warning on Client and does nothing.
        /// </summary>
        /// <param name="adapter">Network adapter (PUN2 or mock).</param>
        /// <param name="action">Action to execute on Host.</param>
        /// <param name="operationName">Name for logging.</param>
        /// <returns>True if executed (Host), false if blocked (Client).</returns>
        public static bool ExecuteOnHost(INetworkAdapter adapter, System.Action action, string operationName)
        {
            if (adapter.IsHost)
            {
                action.Invoke();
                return true;
            }
            else
            {
                UnityEngine.Debug.LogWarning($"[Network] {operationName} attempted on Client — blocked (Host authority)");
                return false;
            }
        }

        /// <summary>
        /// Send RPC to Host for validation.
        /// If already Host, executes locally instead of sending RPC.
        /// </summary>
        /// <param name="adapter">Network adapter (PUN2 or mock).</param>
        /// <param name="rpcName">RPC constant from NetworkRPCs.</param>
        /// <param name="parameters">RPC parameters.</param>
        public static void RequestFromClient(INetworkAdapter adapter, string rpcName, params object[] parameters)
        {
            if (adapter.IsHost)
            {
                UnityEngine.Debug.LogWarning($"[Network] {rpcName} requested on Host — execute locally");
                return;
            }
            adapter.SendRPC(rpcName, RPCSendTarget.MasterClient, parameters);
        }

        /// <summary>
        /// Broadcast RPC to all players. Host only.
        /// </summary>
        /// <param name="adapter">Network adapter (PUN2 or mock).</param>
        /// <param name="rpcName">RPC constant from NetworkRPCs.</param>
        /// <param name="parameters">RPC parameters.</param>
        /// <returns>True if broadcast (Host), false if blocked (Client).</returns>
        public static bool BroadcastFromHost(INetworkAdapter adapter, string rpcName, params object[] parameters)
        {
            if (!adapter.IsHost)
            {
                UnityEngine.Debug.LogWarning($"[Network] {rpcName} broadcast attempted on Client — blocked");
                return false;
            }
            adapter.SendRPC(rpcName, RPCSendTarget.All, parameters);
            return true;
        }
    }
}
