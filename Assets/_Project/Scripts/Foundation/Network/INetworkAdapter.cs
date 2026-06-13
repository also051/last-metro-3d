// ============================================================================
// INetworkAdapter.cs — Last Metro Foundation
// ============================================================================
// Abstraction over Photon PUN2 network operations for testability.
// HostAuthorityGuard depends on this interface instead of PhotonNetwork directly.
// In production, PUN2NetworkAdapter implements this; in tests, MockNetworkAdapter.
//
// ADR-0003: Host Authority Enforcement.
// ============================================================================

namespace LastMetro.Network
{
    /// <summary>
    /// Target for RPC delivery. Maps to PUN2's RpcTarget enum.
    /// </summary>
    public enum RPCSendTarget
    {
        /// <summary>Send to MasterClient (Host) only.</summary>
        MasterClient,

        /// <summary>Send to all players including sender.</summary>
        All,

        /// <summary>Send to all players except sender.</summary>
        Others
    }

    /// <summary>
    /// Abstraction over Photon PUN2 network operations.
    /// Enables unit testing of network logic without PUN2 dependency.
    /// </summary>
    public interface INetworkAdapter
    {
        /// <summary>Whether the local player is the Host (MasterClient).</summary>
        bool IsHost { get; }

        /// <summary>Whether connected to Photon.</summary>
        bool IsConnected { get; }

        /// <summary>Local player's ActorNumber.</summary>
        int LocalActorId { get; }

        /// <summary>Send an RPC to the specified target.</summary>
        void SendRPC(string rpcName, RPCSendTarget target, params object[] parameters);
    }
}
