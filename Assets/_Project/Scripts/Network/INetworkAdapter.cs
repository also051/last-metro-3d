// ============================================================================
// INetworkAdapter.cs — Last Metro Network
// ============================================================================
// Abstracts all network operations behind testable interfaces.
// Production implementation wraps PUN2; tests use in-memory mocks.
//
// Three layers:
//   1. Room management (create/join/leave)
//   2. Player management (spawn/sync/kick)
//   3. Messaging (RPC/reliable/unreliable)
// ============================================================================

using System;
using System.Collections.Generic;

namespace LastMetro.Network
{
    /// <summary>
    /// Network connection state.
    /// </summary>
    public enum ConnectionState
    {
        Disconnected = 0,
        Connecting = 1,
        Connected = 2,
        InLobby = 3,
        InRoom = 4
    }

    /// <summary>
    /// Message delivery mode.
    /// </summary>
    public enum DeliveryMode
    {
        Reliable = 0,       // Guaranteed delivery (TCP-like)
        Unreliable = 1,     // Best effort (UDP-like)
        ReliableOrdered = 2 // Guaranteed + ordered (TCP)
    }

    /// <summary>
    /// Network adapter interface: room management.
    /// </summary>
    public interface INetworkRoomAdapter
    {
        ConnectionState State { get; }

        /// <summary>
        /// Create a room with settings. Returns room ID.
        /// </summary>
        string CreateRoom(NetworkRoomSettings settings);

        /// <summary>
        /// Join a room by ID. Returns success.
        /// </summary>
        bool JoinRoom(string roomId);

        /// <summary>
        /// Join any available room matching settings.
        /// </summary>
        bool JoinRandomRoom(NetworkRoomSettings filter = null);

        /// <summary>
        /// Leave the current room.
        /// </summary>
        void LeaveRoom();

        /// <summary>
        /// Get current room data. Null if not in room.
        /// </summary>
        NetworkRoom GetCurrentRoom();

        /// <summary>
        /// Get list of available rooms (lobby).
        /// </summary>
        IReadOnlyList<NetworkRoomInfo> GetRoomList();

        /// <summary>
        /// Set player ready state in current room.
        /// </summary>
        void SetReady(bool ready);

        /// <summary>
        /// Kick a player from the room (host only).
        /// </summary>
        bool KickPlayer(int actorId);
    }

    /// <summary>
    /// Network adapter interface: player sync.
    /// </summary>
    public interface INetworkPlayerAdapter
    {
        /// <summary>
        /// Get local player actor ID.
        /// </summary>
        int LocalActorId { get; }

        /// <summary>
        /// Check if local player is the host/master client.
        /// </summary>
        bool IsHost { get; }

        /// <summary>
        /// Get all players in the room.
        /// </summary>
        IReadOnlyList<NetworkPlayerData> GetPlayers();

        /// <summary>
        /// Get a specific player by actor ID.
        /// </summary>
        NetworkPlayerData GetPlayer(int actorId);

        /// <summary>
        /// Update local player's sync data.
        /// </summary>
        void UpdateLocalPlayer(NetworkPlayerData data);
    }

    /// <summary>
    /// Network adapter interface: messaging (RPC-like).
    /// </summary>
    public interface INetworkMessageAdapter
    {
        /// <summary>
        /// Send a message to all players.
        /// </summary>
        void SendToAll(string eventType, byte[] data, DeliveryMode mode);

        /// <summary>
        /// Send a message to a specific player.
        /// </summary>
        void SendToPlayer(int actorId, string eventType, byte[] data, DeliveryMode mode);

        /// <summary>
        /// Send a message to the host.
        /// </summary>
        void SendToHost(string eventType, byte[] data, DeliveryMode mode);

        /// <summary>
        /// Register a message handler.
        /// </summary>
        void OnMessage(string eventType, Action<int, byte[]> handler);

        /// <summary>
        /// Unregister a message handler.
        /// </summary>
        void OffMessage(string eventType, Action<int, byte[]> handler);
    }

    /// <summary>
    /// Combined game network adapter interface (room + player + messaging).
    /// Note: Foundation has a simpler INetworkAdapter for host authority checks.
    /// This is the full gameplay network adapter.
    /// </summary>
    public interface IGameNetworkAdapter : INetworkRoomAdapter, INetworkPlayerAdapter, INetworkMessageAdapter
    {
    }
}
