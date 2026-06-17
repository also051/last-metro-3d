// ============================================================================
// NetworkRoom.cs — Last Metro Network
// ============================================================================
// Room data structures: settings, state, player list, and room info
// for lobby browsing.
// ============================================================================

using System;
using System.Collections.Generic;

namespace LastMetro.Network
{
    /// <summary>
    /// Game mode for the room.
    /// </summary>
    public enum GameMode
    {
        Cooperative = 0,  // Standard 4-player co-op
        Solo = 1,         // Single player
        Custom = 2        // Custom rules
    }

    /// <summary>
    /// Room creation/join settings.
    /// </summary>
    [Serializable]
    public class NetworkRoomSettings
    {
        public string RoomName;
        public int MaxPlayers = 4;
        public GameMode Mode = GameMode.Cooperative;
        public string Password;       // null = no password
        public int FloorIndex;
        public string Seed;           // null = random
        public bool IsVisible = true; // false = private (invite only)
        public float PlayerSpeedMultiplier = 1f;
        public float DifficultyMultiplier = 1f;
    }

    /// <summary>
    /// Compact room info for lobby listing (bandwidth-efficient).
    /// </summary>
    [Serializable]
    public class NetworkRoomInfo
    {
        public string RoomId;
        public string RoomName;
        public int PlayerCount;
        public int MaxPlayers;
        public GameMode Mode;
        public bool HasPassword;
        public int FloorIndex;
        public bool IsVisible;
    }

    /// <summary>
    /// Player entry in a room.
    /// </summary>
    [Serializable]
    public class NetworkRoomPlayer
    {
        public int ActorId;
        public string PlayerName;
        public bool IsReady;
        public bool IsHost;
        public int CharacterIndex; // Selected character
        public float JoinTime;
    }

    /// <summary>
    /// Full room state (synced to all players).
    /// </summary>
    [Serializable]
    public class NetworkRoom
    {
        public string RoomId;
        public NetworkRoomSettings Settings;
        public List<NetworkRoomPlayer> Players = new List<NetworkRoomPlayer>();
        public bool IsPlaying;
        public float StartTime;

        /// <summary>
        /// Current player count.
        /// </summary>
        public int PlayerCount => Players.Count;

        /// <summary>
        /// Check if all players are ready.
        /// </summary>
        public bool AllReady
        {
            get
            {
                if (Players.Count == 0) return false;
                foreach (var p in Players)
                    if (!p.IsReady) return false;
                return true;
            }
        }

        /// <summary>
        /// Check if room is full.
        /// </summary>
        public bool IsFull => Players.Count >= Settings.MaxPlayers;

        /// <summary>
        /// Get player by actor ID.
        /// </summary>
        public NetworkRoomPlayer GetPlayer(int actorId)
        {
            foreach (var p in Players)
                if (p.ActorId == actorId) return p;
            return null;
        }

        /// <summary>
        /// Get the host player.
        /// </summary>
        public NetworkRoomPlayer GetHost()
        {
            foreach (var p in Players)
                if (p.IsHost) return p;
            return null;
        }

        /// <summary>
        /// Check if a player is in this room.
        /// </summary>
        public bool HasPlayer(int actorId) => GetPlayer(actorId) != null;

        /// <summary>
        /// Convert to compact info for lobby listing.
        /// </summary>
        public NetworkRoomInfo ToRoomInfo()
        {
            return new NetworkRoomInfo
            {
                RoomId = RoomId,
                RoomName = Settings.RoomName,
                PlayerCount = PlayerCount,
                MaxPlayers = Settings.MaxPlayers,
                Mode = Settings.Mode,
                HasPassword = !string.IsNullOrEmpty(Settings.Password),
                FloorIndex = Settings.FloorIndex,
                IsVisible = Settings.IsVisible
            };
        }
    }
}
