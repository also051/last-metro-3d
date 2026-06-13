// ============================================================================
// LobbyPlayerInfo.cs — Last Metro Lobby
// ============================================================================
// Player information data class for lobby display.
// Immutable — created from PUN2 Player data.
// ============================================================================

namespace LastMetro.Lobby
{
    /// <summary>
    /// Player information for lobby display.
    /// </summary>
    public readonly struct LobbyPlayerInfo
    {
        public readonly int ActorId;
        public readonly string PlayerName;
        public readonly bool IsReady;
        public readonly bool IsHost;
        public readonly int Ping;

        public LobbyPlayerInfo(int actorId, string playerName, bool isReady, bool isHost, int ping)
        {
            ActorId = actorId;
            PlayerName = playerName;
            IsReady = isReady;
            IsHost = isHost;
            Ping = ping;
        }

        public override string ToString()
        {
            return $"{PlayerName} (#{ActorId}) Ready={IsReady} Host={IsHost} Ping={Ping}ms";
        }
    }
}
