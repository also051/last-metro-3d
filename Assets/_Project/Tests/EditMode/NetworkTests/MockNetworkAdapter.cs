// ============================================================================
// MockNetworkAdapter.cs — Last Metro Tests
// ============================================================================
// In-memory mock implementation of INetworkAdapter for tests.
// ============================================================================

using System;
using System.Collections.Generic;
using LastMetro.Network;

namespace LastMetro.Tests.EditMode.NetworkTests
{
    /// <summary>
    /// Mock network adapter for testing. Simulates room/player/message
    /// operations in-memory without actual networking.
    /// </summary>
    public class MockGameNetworkAdapter : IGameNetworkAdapter
    {
        private ConnectionState _state = ConnectionState.Disconnected;
        private NetworkRoom _currentRoom;
        private int _localActorId = 1;
        private bool _isHost;
        private readonly Dictionary<int, NetworkPlayerData> _players = new Dictionary<int, NetworkPlayerData>();
        private readonly Dictionary<string, List<Action<int, byte[]>>> _handlers = new Dictionary<string, List<Action<int, byte[]>>>();
        private int _nextRoomId = 1;

        // ── Call tracking ────────────────────────────────────────────
        public int CreateRoomCalls;
        public int JoinRoomCalls;
        public int LeaveRoomCalls;
        public List<(string eventType, byte[] data)> SentMessages = new List<(string, byte[])>();

        // ── INetworkRoomAdapter ──────────────────────────────────────

        public ConnectionState State => _state;

        public string CreateRoom(NetworkRoomSettings settings)
        {
            CreateRoomCalls++;
            string roomId = $"room_{_nextRoomId++}";
            _currentRoom = new NetworkRoom
            {
                RoomId = roomId,
                Settings = settings ?? new NetworkRoomSettings(),
                Players = new List<NetworkRoomPlayer>
                {
                    new NetworkRoomPlayer
                    {
                        ActorId = _localActorId,
                        PlayerName = "Host",
                        IsReady = true,
                        IsHost = true
                    }
                }
            };
            _isHost = true;
            _state = ConnectionState.InRoom;
            return roomId;
        }

        public bool JoinRoom(string roomId)
        {
            JoinRoomCalls++;
            if (_currentRoom != null) return false;
            // Simulate joining
            _state = ConnectionState.InRoom;
            _isHost = false;
            return true;
        }

        public bool JoinRandomRoom(NetworkRoomSettings filter = null)
        {
            return JoinRoom("random");
        }

        public void LeaveRoom()
        {
            LeaveRoomCalls++;
            _currentRoom = null;
            _isHost = false;
            _state = ConnectionState.InLobby;
        }

        public NetworkRoom GetCurrentRoom() => _currentRoom;

        public IReadOnlyList<NetworkRoomInfo> GetRoomList()
        {
            return new List<NetworkRoomInfo>();
        }

        public void SetReady(bool ready)
        {
            if (_currentRoom != null)
            {
                var player = _currentRoom.GetPlayer(_localActorId);
                if (player != null) player.IsReady = ready;
            }
        }

        public bool KickPlayer(int actorId)
        {
            if (!_isHost || _currentRoom == null) return false;
            var player = _currentRoom.GetPlayer(actorId);
            if (player == null) return false;
            _currentRoom.Players.Remove(player);
            return true;
        }

        // ── INetworkPlayerAdapter ────────────────────────────────────

        public int LocalActorId => _localActorId;

        public bool IsHost => _isHost;

        public IReadOnlyList<NetworkPlayerData> GetPlayers()
        {
            return new List<NetworkPlayerData>(_players.Values);
        }

        public NetworkPlayerData GetPlayer(int actorId)
        {
            return _players.TryGetValue(actorId, out var data) ? data : null;
        }

        public void UpdateLocalPlayer(NetworkPlayerData data)
        {
            _players[data.ActorId] = data;
        }

        // ── INetworkMessageAdapter ───────────────────────────────────

        public void SendToAll(string eventType, byte[] data, DeliveryMode mode)
        {
            SentMessages.Add((eventType, data));
        }

        public void SendToPlayer(int actorId, string eventType, byte[] data, DeliveryMode mode)
        {
            SentMessages.Add((eventType, data));
        }

        public void SendToHost(string eventType, byte[] data, DeliveryMode mode)
        {
            SentMessages.Add((eventType, data));
        }

        public void OnMessage(string eventType, Action<int, byte[]> handler)
        {
            if (!_handlers.ContainsKey(eventType))
                _handlers[eventType] = new List<Action<int, byte[]>>();
            _handlers[eventType].Add(handler);
        }

        public void OffMessage(string eventType, Action<int, byte[]> handler)
        {
            if (_handlers.ContainsKey(eventType))
                _handlers[eventType].Remove(handler);
        }

        // ── Test helpers ─────────────────────────────────────────────

        public void SetLocalActorId(int id) => _localActorId = id;
        public void SetIsHost(bool isHost) => _isHost = isHost;

        public void SimulateMessage(string eventType, int senderId, byte[] data)
        {
            if (_handlers.TryGetValue(eventType, out var handlers))
            {
                foreach (var h in handlers)
                    h(senderId, data);
            }
        }

        public void Reset()
        {
            _state = ConnectionState.Disconnected;
            _currentRoom = null;
            _players.Clear();
            _handlers.Clear();
            CreateRoomCalls = 0;
            JoinRoomCalls = 0;
            LeaveRoomCalls = 0;
            SentMessages.Clear();
        }
    }
}
