// ============================================================================
// ILobbyManager.cs — Last Metro Lobby
// ============================================================================
// LobbyManager interface for room management, ready state, and countdown.
// Methods only — events are EventBus struct events (ADR-0001 pattern).
//
// GDD: design/gdd/lobby-system.md
// ============================================================================

namespace LastMetro.Lobby
{
    /// <summary>
    /// Lobby manager interface. Methods only — events via EventBus.
    /// </summary>
    public interface ILobbyManager
    {
        // ================================================================
        // Room Management
        // ================================================================

        /// <summary>Create a new room with the given config.</summary>
        void CreateRoom(LobbyRoomConfig config);

        /// <summary>Join an existing room by name with optional password.</summary>
        void JoinRoom(string roomName, string password = "");

        /// <summary>Leave the current room.</summary>
        void LeaveRoom();

        /// <summary>Close the room (Host only). Kicks all players.</summary>
        void CloseRoom();

        // ================================================================
        // Ready State
        // ================================================================

        /// <summary>Toggle local player's ready state.</summary>
        void ToggleReady();

        /// <summary>Whether the local player is ready.</summary>
        bool IsLocalReady { get; }

        // ================================================================
        // Countdown
        // ================================================================

        /// <summary>Start the departure countdown (Host only).</summary>
        void StartCountdown();

        /// <summary>Cancel the departure countdown (Host only).</summary>
        void CancelCountdown();

        /// <summary>Whether the countdown is currently active.</summary>
        bool IsCountdownActive { get; }

        /// <summary>Remaining countdown time in seconds.</summary>
        float CountdownRemaining { get; }

        // ================================================================
        // Kick (Host only)
        // ================================================================

        /// <summary>Kick a player from the lobby (Host only).</summary>
        void KickPlayer(int actorId, string reason);

        // ================================================================
        // State Queries
        // ================================================================

        /// <summary>Whether the local player is in a lobby.</summary>
        bool IsInLobby { get; }

        /// <summary>Whether the local player is the Host.</summary>
        bool IsHost { get; }

        /// <summary>Number of online players in the lobby.</summary>
        int OnlinePlayerCount { get; }

        /// <summary>Minimum players required to start.</summary>
        int MinPlayersToStart { get; }

        /// <summary>Whether the game can start (all conditions met).</summary>
        bool CanStart { get; }

        /// <summary>Get all players in the lobby.</summary>
        LobbyPlayerInfo[] GetAllPlayers();

        /// <summary>Get the local player's info.</summary>
        LobbyPlayerInfo GetLocalPlayer();
    }
}
