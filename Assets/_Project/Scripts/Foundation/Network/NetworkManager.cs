// ============================================================================
// NetworkManager.cs — Last Metro Foundation
// ============================================================================
// NetworkManager facade over Photon PUN2.
// Bridges PUN2 callbacks into EventBus struct events.
// Game systems never reference PUN2 directly — they subscribe to EventBus.
//
// When PHOTON_UNITY_NETWORKING is not defined, uses stub implementation
// that logs warnings. Install PUN2 to enable real networking.
//
// ADR-0003: Photon PUN2 Integration Architecture.
// ============================================================================

using UnityEngine;
using LastMetro.Foundation;
using LastMetro.Events;
using LastMetro.Events.Network;

#if PHOTON_UNITY_NETWORKING
using Photon.Pun;
using Photon.Realtime;
#endif

namespace LastMetro.Network
{
    /// <summary>
    /// NetworkManager facade. Bridges PUN2 callbacks to EventBus.
    /// Implements INetworkManager for testability.
    /// </summary>
    public class NetworkManager : MonoBehaviour
#if PHOTON_UNITY_NETWORKING
        , IPunObservable, IMatchmakingCallbacks, IConnectionCallbacks
#endif
        , INetworkManager
    {
        // ================================================================
        // Singleton
        // ================================================================

        private static NetworkManager _instance;
        public static NetworkManager Instance => _instance;

        // ================================================================
        // Configuration
        // ================================================================

        [Header("Photon Settings")]
        [SerializeField] private string _gameVersion = "1.0";
        [SerializeField] private byte _maxPlayersPerRoom = 4;

        // ================================================================
        // State
        // ================================================================

        private bool _isConnected;
        private bool _isInRoom;

        // ================================================================
        // INetworkManager Properties
        // ================================================================

        public bool IsConnected => _isConnected;
        public bool IsInRoom => _isInRoom;

        public bool IsHost
        {
            get
            {
#if PHOTON_UNITY_NETWORKING
                return PhotonNetwork.IsMasterClient;
#else
                return true; // Stub: always host
#endif
            }
        }

        public int LocalActorId
        {
            get
            {
#if PHOTON_UNUNITY_NETWORKING
                return PhotonNetwork.LocalPlayer.ActorNumber;
#else
                return 1; // Stub
#endif
            }
        }

        public string LocalPlayerName
        {
            get
            {
#if PHOTON_UNITY_NETWORKING
                return PhotonNetwork.NickName;
#else
                return "Player"; // Stub
#endif
            }
        }

        public int PlayerCount
        {
            get
            {
#if PHOTON_UNITY_NETWORKING
                return PhotonNetwork.CurrentRoom?.PlayerCount ?? 0;
#else
                return 1; // Stub
#endif
            }
        }

        // ================================================================
        // Lifecycle
        // ================================================================

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        // ================================================================
        // Connection (INetworkManager)
        // ================================================================

        public void Connect()
        {
#if PHOTON_UNITY_NETWORKING
            PhotonNetwork.GameVersion = _gameVersion;
            PhotonNetwork.ConnectUsingSettings();
#else
            UnityEngine.Debug.LogWarning("[NetworkManager] PUN2 not installed — Connect() is stub");
            _isConnected = true;
            EventBus.Publish(new NetworkConnectedEvent());
#endif
        }

        public void Disconnect()
        {
#if PHOTON_UNITY_NETWORKING
            PhotonNetwork.Disconnect();
#else
            UnityEngine.Debug.LogWarning("[NetworkManager] PUN2 not installed — Disconnect() is stub");
            _isConnected = false;
            _isInRoom = false;
            EventBus.Publish(new NetworkDisconnectedEvent("Stub"));
#endif
        }

        // ================================================================
        // Room Management (INetworkManager)
        // ================================================================

        public void CreateRoom(string roomName, RoomOptions options = null)
        {
#if PHOTON_UNITY_NETWORKING
            var punOptions = new Photon.Realtime.RoomOptions
            {
                MaxPlayers = options?.MaxPlayers ?? _maxPlayersPerRoom,
                IsVisible = options?.IsVisible ?? true,
                IsOpen = options?.IsOpen ?? true,
                CustomRoomPropertiesForLobby = new string[]
                {
                    RoomPropertyKeys.GameState,
                    RoomPropertyKeys.AnomalyState,
                    RoomPropertyKeys.StationId
                }
            };
            PhotonNetwork.CreateRoom(roomName, punOptions);
#else
            UnityEngine.Debug.LogWarning("[NetworkManager] PUN2 not installed — CreateRoom() is stub");
            _isInRoom = true;
            EventBus.Publish(new NetworkRoomJoinedEvent(roomName, 1));
#endif
        }

        public void JoinRoom(string roomName)
        {
#if PHOTON_UNITY_NETWORKING
            PhotonNetwork.JoinRoom(roomName);
#else
            UnityEngine.Debug.LogWarning("[NetworkManager] PUN2 not installed — JoinRoom() is stub");
            _isInRoom = true;
            EventBus.Publish(new NetworkRoomJoinedEvent(roomName, 1));
#endif
        }

        public void JoinRandomRoom()
        {
#if PHOTON_UNITY_NETWORKING
            PhotonNetwork.JoinRandomRoom();
#else
            UnityEngine.Debug.LogWarning("[NetworkManager] PUN2 not installed — JoinRandomRoom() is stub");
#endif
        }

        public void LeaveRoom()
        {
#if PHOTON_UNITY_NETWORKING
            PhotonNetwork.LeaveRoom();
#else
            UnityEngine.Debug.LogWarning("[NetworkManager] PUN2 not installed — LeaveRoom() is stub");
            _isInRoom = false;
            EventBus.Publish(new NetworkRoomLeftEvent());
#endif
        }

        // ================================================================
        // Properties (INetworkManager)
        // ================================================================

        public void SetRoomProperty(string key, object value)
        {
#if PHOTON_UNITY_NETWORKING
            if (!IsHost)
            {
                UnityEngine.Debug.LogWarning($"[NetworkManager] SetRoomProperty blocked on Client");
                return;
            }
            var props = new ExitGames.Client.Photon.Hashtable { { key, value } };
            PhotonNetwork.CurrentRoom.SetCustomProperties(props);
#else
            UnityEngine.Debug.LogWarning("[NetworkManager] PUN2 not installed — SetRoomProperty() is stub");
#endif
        }

        public T GetRoomProperty<T>(string key, T defaultValue = default)
        {
#if PHOTON_UNITY_NETWORKING
            var room = PhotonNetwork.CurrentRoom;
            if (room == null) return defaultValue;
            var props = room.CustomProperties;
            if (props.ContainsKey(key))
                return (T)props[key];
            return defaultValue;
#else
            return defaultValue;
#endif
        }

        public void SetPlayerProperty(int actorId, string key, object value)
        {
#if PHOTON_UNITY_NETWORKING
            var player = PhotonNetwork.CurrentRoom?.GetPlayer(actorId);
            if (player == null) return;
            var props = new ExitGames.Client.Photon.Hashtable { { key, value } };
            player.SetCustomProperties(props);
#else
            UnityEngine.Debug.LogWarning("[NetworkManager] PUN2 not installed — SetPlayerProperty() is stub");
#endif
        }

        public T GetPlayerProperty<T>(int actorId, string key, T defaultValue = default)
        {
#if PHOTON_UNITY_NETWORKING
            var player = PhotonNetwork.CurrentRoom?.GetPlayer(actorId);
            if (player == null) return defaultValue;
            var props = player.CustomProperties;
            if (props.ContainsKey(key))
                return (T)props[key];
            return defaultValue;
#else
            return defaultValue;
#endif
        }

        // ================================================================
        // PUN2 Callbacks → EventBus Bridge
        // (Only compiled when PUN2 is installed)
        // ================================================================

#if PHOTON_UNITY_NETWORKING
        // === Connection Callbacks ===

        public void OnConnected() { }

        public void OnConnectedToMaster()
        {
            _isConnected = true;
            EventBus.Publish(new NetworkConnectedEvent());
        }

        public void OnDisconnected(DisconnectCause cause)
        {
            _isConnected = false;
            _isInRoom = false;
            EventBus.Publish(new NetworkDisconnectedEvent(cause.ToString()));
        }

        public void OnRegionListReceived(RegionHandler regionHandler) { }

        public void OnCustomAuthenticationResponse(Dictionary<string, object> data) { }

        public void OnCustomAuthenticationFailed(string debugMessage) { }

        // === Matchmaking Callbacks ===

        public void OnJoinedRoom()
        {
            _isInRoom = true;
            var room = PhotonNetwork.CurrentRoom;
            EventBus.Publish(new NetworkRoomJoinedEvent(room.Name, room.PlayerCount));
            SyncCurrentRoomProperties();
        }

        public void OnLeftRoom()
        {
            _isInRoom = false;
            EventBus.Publish(new NetworkRoomLeftEvent());
        }

        public void OnPlayerEnteredRoom(Player newPlayer)
        {
            EventBus.Publish(new NetworkPlayerJoinedEvent(
                newPlayer.ActorNumber, newPlayer.NickName));
        }

        public void OnPlayerLeftRoom(Player otherPlayer)
        {
            EventBus.Publish(new NetworkPlayerLeftEvent(
                otherPlayer.ActorNumber, otherPlayer.NickName));
        }

        public void OnMasterClientSwitched(Player newMaster)
        {
            EventBus.Publish(new NetworkHostMigratedEvent(
                newMaster.ActorNumber, newMaster.NickName));
        }

        public void OnCreateRoomFailed(short returnCode, string message)
        {
            UnityEngine.Debug.LogError($"[NetworkManager] CreateRoom failed: {message}");
        }

        public void OnCreateRoomCreated(Room room) { }

        public void OnJoinRoomFailed(short returnCode, string message)
        {
            UnityEngine.Debug.LogError($"[NetworkManager] JoinRoom failed: {message}");
        }

        public void OnJoinRandomFailed(short returnCode, string message)
        {
            UnityEngine.Debug.LogError($"[NetworkManager] JoinRandomRoom failed: {message}");
        }

        public void OnFriendListUpdated(List<FriendInfo> friendList) { }

        // === Room/Player Properties → EventBus ===

        public void OnRoomPropertiesUpdate(ExitGames.Client.Photon.Hashtable changedProps)
        {
            if (changedProps.ContainsKey(RoomPropertyKeys.GameState))
            {
                var newState = (GameState)(int)changedProps[RoomPropertyKeys.GameState];
                EventBus.Publish(new NetworkGameStateChangedEvent(newState));
            }

            if (changedProps.ContainsKey(RoomPropertyKeys.AnomalyState))
            {
                var newState = (AnomalyState)(int)changedProps[RoomPropertyKeys.AnomalyState];
                EventBus.Publish(new NetworkAnomalyStateChangedEvent(newState));
            }

            if (changedProps.ContainsKey(RoomPropertyKeys.StationId))
            {
                var stationId = (string)changedProps[RoomPropertyKeys.StationId];
                EventBus.Publish(new NetworkStationChangedEvent(stationId));
            }
        }

        public void OnPlayerPropertiesUpdate(Player targetPlayer, ExitGames.Client.Photon.Hashtable changedProps)
        {
            if (changedProps.ContainsKey(PlayerPropertyKeys.Sanity))
            {
                var sanity = (float)changedProps[PlayerPropertyKeys.Sanity];
                EventBus.Publish(new NetworkPlayerSanityChangedEvent(
                    targetPlayer.ActorNumber, sanity));
            }

            if (changedProps.ContainsKey(PlayerPropertyKeys.IsAlive))
            {
                var isAlive = (bool)changedProps[PlayerPropertyKeys.IsAlive];
                EventBus.Publish(new NetworkPlayerAliveChangedEvent(
                    targetPlayer.ActorNumber, isAlive));
            }
        }

        // === IPunObservable (position sync) ===

        public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
        {
            // Position sync will be implemented in PlayerSync story
        }

        // ================================================================
        // Late-join sync
        // ================================================================

        private void SyncCurrentRoomProperties()
        {
            var room = PhotonNetwork.CurrentRoom;
            if (room == null) return;

            var props = room.CustomProperties;

            if (props.ContainsKey(RoomPropertyKeys.GameState))
            {
                EventBus.Publish(new NetworkGameStateChangedEvent(
                    (GameState)(int)props[RoomPropertyKeys.GameState]));
            }

            if (props.ContainsKey(RoomPropertyKeys.AnomalyState))
            {
                EventBus.Publish(new NetworkAnomalyStateChangedEvent(
                    (AnomalyState)(int)props[RoomPropertyKeys.AnomalyState]));
            }

            if (props.ContainsKey(RoomPropertyKeys.StationId))
            {
                EventBus.Publish(new NetworkStationChangedEvent(
                    (string)props[RoomPropertyKeys.StationId]));
            }
        }
#endif
    }
}
