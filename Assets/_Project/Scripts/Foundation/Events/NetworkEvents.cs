// ============================================================================
// NetworkEvents.cs — Last Metro Foundation
// ============================================================================
// Network event structs bridged from Photon PUN2 callbacks via EventBus.
// All events are readonly structs, type-safe, zero heap allocation.
// Convention: PascalCase name ending in "Event", namespace LastMetro.Events.Network.
//
// Note: Some events carry string fields (RoomName, PlayerName, etc.) because
// network data inherently needs strings. Core game events avoid strings.
//
// ADR-0003: Photon PUN2 Integration — EventBus bridge pattern.
// ============================================================================

using LastMetro.Events;

namespace LastMetro.Events.Network
{
    // ====================================================================
    // Room Events
    // ====================================================================

    /// <summary>
    /// Published when local player joins a room.
    /// Bridged from: OnJoinedRoom()
    /// </summary>
    public readonly struct NetworkRoomJoinedEvent
    {
        public readonly string RoomName;
        public readonly int PlayerCount;

        public NetworkRoomJoinedEvent(string roomName, int playerCount)
        {
            RoomName = roomName;
            PlayerCount = playerCount;
        }
    }

    /// <summary>
    /// Published when local player leaves a room.
    /// Bridged from: OnLeftRoom()
    /// </summary>
    public readonly struct NetworkRoomLeftEvent { }

    // ====================================================================
    // Player Events
    // ====================================================================

    /// <summary>
    /// Published when a remote player joins the room.
    /// Bridged from: OnPlayerEnteredRoom(Player)
    /// </summary>
    public readonly struct NetworkPlayerJoinedEvent
    {
        public readonly int ActorId;
        public readonly string PlayerName;

        public NetworkPlayerJoinedEvent(int actorId, string playerName)
        {
            ActorId = actorId;
            PlayerName = playerName;
        }
    }

    /// <summary>
    /// Published when a remote player leaves the room.
    /// Bridged from: OnPlayerLeftRoom(Player)
    /// </summary>
    public readonly struct NetworkPlayerLeftEvent
    {
        public readonly int ActorId;
        public readonly string PlayerName;

        public NetworkPlayerLeftEvent(int actorId, string playerName)
        {
            ActorId = actorId;
            PlayerName = playerName;
        }
    }

    /// <summary>
    /// Published when Host (MasterClient) migrates to a new player.
    /// Bridged from: OnMasterClientSwitched(Player)
    /// </summary>
    public readonly struct NetworkHostMigratedEvent
    {
        public readonly int NewHostActorId;
        public readonly string NewHostName;

        public NetworkHostMigratedEvent(int actorId, string name)
        {
            NewHostActorId = actorId;
            NewHostName = name;
        }
    }

    // ====================================================================
    // Game State Events (Custom Properties → EventBus)
    // ====================================================================

    /// <summary>
    /// Published when Room Custom Property "gs" (GameState) changes.
    /// Bridged from: OnRoomPropertiesUpdate()
    /// </summary>
    public readonly struct NetworkGameStateChangedEvent
    {
        public readonly GameState NewState;

        public NetworkGameStateChangedEvent(GameState state) => NewState = state;
    }

    /// <summary>
    /// Published when Room Custom Property "as" (AnomalyState) changes.
    /// Bridged from: OnRoomPropertiesUpdate()
    /// </summary>
    public readonly struct NetworkAnomalyStateChangedEvent
    {
        public readonly AnomalyState NewState;

        public NetworkAnomalyStateChangedEvent(AnomalyState state) => NewState = state;
    }

    /// <summary>
    /// Published when Room Custom Property "sid" (StationId) changes.
    /// Bridged from: OnRoomPropertiesUpdate()
    /// </summary>
    public readonly struct NetworkStationChangedEvent
    {
        public readonly string StationId;

        public NetworkStationChangedEvent(string id) => StationId = id;
    }

    // ====================================================================
    // Player Properties Events (Player Properties → EventBus)
    // ====================================================================

    /// <summary>
    /// Published when Player Custom Property "san" (Sanity) changes.
    /// Bridged from: OnPlayerPropertiesUpdate(Player, Hashtable)
    /// </summary>
    public readonly struct NetworkPlayerSanityChangedEvent
    {
        public readonly int ActorId;
        public readonly float Sanity;

        public NetworkPlayerSanityChangedEvent(int actorId, float sanity)
        {
            ActorId = actorId;
            Sanity = sanity;
        }
    }

    /// <summary>
    /// Published when Player Custom Property "alive" (IsAlive) changes.
    /// Bridged from: OnPlayerPropertiesUpdate(Player, Hashtable)
    /// </summary>
    public readonly struct NetworkPlayerAliveChangedEvent
    {
        public readonly int ActorId;
        public readonly bool IsAlive;

        public NetworkPlayerAliveChangedEvent(int actorId, bool isAlive)
        {
            ActorId = actorId;
            IsAlive = isAlive;
        }
    }

    // ====================================================================
    // Connection Events
    // ====================================================================

    /// <summary>
    /// Published when disconnected from Photon.
    /// Bridged from: OnDisconnected(DisconnectCause)
    /// </summary>
    public readonly struct NetworkDisconnectedEvent
    {
        public readonly string Cause;

        public NetworkDisconnectedEvent(string cause) => Cause = cause;
    }

    /// <summary>
    /// Published when connected to Photon Master Server.
    /// Bridged from: OnConnectedToMaster()
    /// </summary>
    public readonly struct NetworkConnectedEvent { }
}
