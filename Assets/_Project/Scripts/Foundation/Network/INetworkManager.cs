// ============================================================================
// INetworkManager.cs — Last Metro Foundation
// ============================================================================
// NetworkManager interface for Photon PUN2 facade.
// Methods only — events are EventBus struct events (ADR-0001 pattern).
// This interface enables testing and future migration from PUN2.
//
// ADR-0003: NetworkManager Facade over PUN2.
// ============================================================================

namespace LastMetro.Network
{
    /// <summary>
    /// NetworkManager facade interface. Methods only — events via EventBus.
    /// Implementations: PUN2NetworkManager (production), MockNetworkManager (tests).
    /// </summary>
    public interface INetworkManager
    {
        // ================================================================
        // Connection
        // ================================================================

        /// <summary>Connect to Photon Cloud.</summary>
        void Connect();

        /// <summary>Disconnect from Photon Cloud.</summary>
        void Disconnect();

        /// <summary>Whether connected to Photon Cloud.</summary>
        bool IsConnected { get; }

        // ================================================================
        // Room Management
        // ================================================================

        /// <summary>Create a new room.</summary>
        void CreateRoom(string roomName, RoomOptions options = null);

        /// <summary>Join an existing room by name.</summary>
        void JoinRoom(string roomName);

        /// <summary>Join a random available room.</summary>
        void JoinRandomRoom();

        /// <summary>Leave the current room.</summary>
        void LeaveRoom();

        /// <summary>Whether currently in a room.</summary>
        bool IsInRoom { get; }

        // ================================================================
        // Player Queries
        // ================================================================

        /// <summary>Whether the local player is the Host (MasterClient).</summary>
        bool IsHost { get; }

        /// <summary>Local player's ActorNumber.</summary>
        int LocalActorId { get; }

        /// <summary>Local player's display name.</summary>
        string LocalPlayerName { get; }

        /// <summary>Number of players in the current room.</summary>
        int PlayerCount { get; }

        // ================================================================
        // Room Properties (Host writes, all read)
        // ================================================================

        /// <summary>Set a Room Custom Property. Host only.</summary>
        void SetRoomProperty(string key, object value);

        /// <summary>Get a Room Custom Property value.</summary>
        T GetRoomProperty<T>(string key, T defaultValue = default);

        // ================================================================
        // Player Properties (authority varies by property)
        // ================================================================

        /// <summary>Set a Player Custom Property for a specific player.</summary>
        void SetPlayerProperty(int actorId, string key, object value);

        /// <summary>Get a Player Custom Property value.</summary>
        T GetPlayerProperty<T>(int actorId, string key, T defaultValue = default);
    }

    /// <summary>
    /// Room creation options. Maps to PUN2's RoomOptions.
    /// </summary>
    public class RoomOptions
    {
        /// <summary>Maximum players in the room (default: 4).</summary>
        public byte MaxPlayers { get; set; } = 4;

        /// <summary>Whether the room is visible in the lobby (default: true).</summary>
        public bool IsVisible { get; set; } = true;

        /// <summary>Whether the room is open for joining (default: true).</summary>
        public bool IsOpen { get; set; } = true;

        /// <summary>Room password (empty = no password).</summary>
        public string Password { get; set; } = string.Empty;
    }
}
