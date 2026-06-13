// ============================================================================
// LobbyEvents.cs — Last Metro Foundation
// ============================================================================
// Lobby event structs for lobby system communication via EventBus.
// All events are readonly structs, type-safe, zero heap allocation.
//
// Usage:
//   EventBus.Subscribe<LobbyEnteredEvent>(evt => ShowLobbyUI());
//   EventBus.Publish(new PlayerReadyChangedEvent(actorId, true));
// ============================================================================

namespace LastMetro.Events.Lobby
{
    /// <summary>
    /// Published when local player enters a lobby (room created or joined).
    /// </summary>
    public readonly struct LobbyEnteredEvent
    {
        public readonly string RoomName;
        public readonly bool IsHost;

        public LobbyEnteredEvent(string roomName, bool isHost)
        {
            RoomName = roomName;
            IsHost = isHost;
        }
    }

    /// <summary>
    /// Published when local player leaves a lobby.
    /// </summary>
    public readonly struct LobbyExitedEvent { }

    /// <summary>
    /// Published when any player's ready state changes.
    /// </summary>
    public readonly struct PlayerReadyChangedEvent
    {
        public readonly int ActorId;
        public readonly bool IsReady;

        public PlayerReadyChangedEvent(int actorId, bool isReady)
        {
            ActorId = actorId;
            IsReady = isReady;
        }
    }

    /// <summary>
    /// Published when the departure countdown starts.
    /// </summary>
    public readonly struct CountdownStartedEvent
    {
        public readonly float Duration;

        public CountdownStartedEvent(float duration) => Duration = duration;
    }

    /// <summary>
    /// Published when the departure countdown is cancelled.
    /// </summary>
    public readonly struct CountdownCancelledEvent
    {
        public readonly string Reason;

        public CountdownCancelledEvent(string reason) => Reason = reason;
    }

    /// <summary>
    /// Published when the game starts (countdown reaches zero).
    /// </summary>
    public readonly struct GameStartedEvent
    {
        public readonly int RunSeed;
        public readonly string StationId;

        public GameStartedEvent(int runSeed, string stationId)
        {
            RunSeed = runSeed;
            StationId = stationId;
        }
    }

    /// <summary>
    /// Published when a player is kicked from the lobby.
    /// </summary>
    public readonly struct PlayerKickedEvent
    {
        public readonly int ActorId;
        public readonly string Reason;

        public PlayerKickedEvent(int actorId, string reason)
        {
            ActorId = actorId;
            Reason = reason;
        }
    }

    /// <summary>
    /// Published when the Host closes the room.
    /// </summary>
    public readonly struct RoomClosedEvent { }

    /// <summary>
    /// Published when Host migrates to a new player in lobby.
    /// </summary>
    public readonly struct HostChangedEvent
    {
        public readonly int NewHostActorId;

        public HostChangedEvent(int newHostActorId) => NewHostActorId = newHostActorId;
    }
}
