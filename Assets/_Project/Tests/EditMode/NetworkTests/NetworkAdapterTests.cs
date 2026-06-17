// ============================================================================
// NetworkAdapterTests.cs — Last Metro Tests
// ============================================================================
// Tests for MockNetworkAdapter: room lifecycle, player management,
// and message sending.
// ============================================================================

using System;
using NUnit.Framework;
using LastMetro.Network;

namespace LastMetro.Tests.EditMode.NetworkTests
{
    [TestFixture]
    public class NetworkAdapterTests
    {
        private MockGameNetworkAdapter _adapter;

        [SetUp]
        public void SetUp()
        {
            _adapter = new MockGameNetworkAdapter();
        }

        // ── Connection state ─────────────────────────────────────────

        [Test]
        public void InitialState_Disconnected()
        {
            Assert.AreEqual(ConnectionState.Disconnected, _adapter.State);
        }

        // ── Room lifecycle ───────────────────────────────────────────

        [Test]
        public void CreateRoom_ChangesToInRoom()
        {
            _adapter.CreateRoom(new NetworkRoomSettings { RoomName = "Test" });
            Assert.AreEqual(ConnectionState.InRoom, _adapter.State);
        }

        [Test]
        public void CreateRoom_ReturnsRoomId()
        {
            string roomId = _adapter.CreateRoom(new NetworkRoomSettings());
            Assert.IsNotNull(roomId);
            Assert.IsNotEmpty(roomId);
        }

        [Test]
        public void CreateRoom_SetsHost()
        {
            _adapter.CreateRoom(new NetworkRoomSettings());
            Assert.IsTrue(_adapter.IsHost);
        }

        [Test]
        public void CreateRoom_GetCurrentRoom()
        {
            var settings = new NetworkRoomSettings { RoomName = "MyRoom", MaxPlayers = 4 };
            _adapter.CreateRoom(settings);
            var room = _adapter.GetCurrentRoom();

            Assert.IsNotNull(room);
            Assert.AreEqual("MyRoom", room.Settings.RoomName);
            Assert.AreEqual(1, room.PlayerCount);
        }

        [Test]
        public void LeaveRoom_ChangesToInLobby()
        {
            _adapter.CreateRoom(new NetworkRoomSettings());
            _adapter.LeaveRoom();
            Assert.AreEqual(ConnectionState.InLobby, _adapter.State);
            Assert.IsNull(_adapter.GetCurrentRoom());
        }

        [Test]
        public void LeaveRoom_ClearsHost()
        {
            _adapter.CreateRoom(new NetworkRoomSettings());
            _adapter.LeaveRoom();
            Assert.IsFalse(_adapter.IsHost);
        }

        // ── Ready state ──────────────────────────────────────────────

        [Test]
        public void SetReady_UpdatesPlayer()
        {
            _adapter.CreateRoom(new NetworkRoomSettings());
            _adapter.SetReady(true);
            var room = _adapter.GetCurrentRoom();
            Assert.IsTrue(room.GetPlayer(_adapter.LocalActorId).IsReady);
        }

        // ── Kick ─────────────────────────────────────────────────────

        [Test]
        public void KickPlayer_AsHost_RemovesPlayer()
        {
            _adapter.CreateRoom(new NetworkRoomSettings());
            var room = _adapter.GetCurrentRoom();
            room.Players.Add(new NetworkRoomPlayer { ActorId = 2, PlayerName = "Guest" });

            bool kicked = _adapter.KickPlayer(2);
            Assert.IsTrue(kicked);
            Assert.AreEqual(1, room.PlayerCount);
        }

        [Test]
        public void KickPlayer_NotHost_ReturnsFalse()
        {
            _adapter.CreateRoom(new NetworkRoomSettings());
            _adapter.SetIsHost(false);
            Assert.IsFalse(_adapter.KickPlayer(1));
        }

        // ── Messaging ────────────────────────────────────────────────

        [Test]
        public void SendToAll_TracksCall()
        {
            _adapter.SendToAll("test", new byte[] { 1, 2 }, DeliveryMode.Reliable);
            Assert.AreEqual(1, _adapter.SentMessages.Count);
            Assert.AreEqual("test", _adapter.SentMessages[0].eventType);
        }

        [Test]
        public void OnMessage_ReceivesCallback()
        {
            int receivedId = 0;
            byte[] receivedData = null;
            _adapter.OnMessage("test", (id, data) => { receivedId = id; receivedData = data; });

            _adapter.SimulateMessage("test", 42, new byte[] { 5, 6 });

            Assert.AreEqual(42, receivedId);
            Assert.AreEqual(2, receivedData.Length);
        }

        [Test]
        public void OffMessage_Unsubscribes()
        {
            int callCount = 0;
            Action<int, byte[]> handler = (id, data) => callCount++;
            _adapter.OnMessage("test", handler);
            _adapter.OffMessage("test", handler);

            _adapter.SimulateMessage("test", 1, new byte[0]);
            Assert.AreEqual(0, callCount);
        }

        // ── Call tracking ────────────────────────────────────────────

        [Test]
        public void CreateRoom_IncrementsCounter()
        {
            _adapter.CreateRoom(new NetworkRoomSettings());
            _adapter.CreateRoom(new NetworkRoomSettings());
            Assert.AreEqual(2, _adapter.CreateRoomCalls);
        }

        [Test]
        public void LeaveRoom_IncrementsCounter()
        {
            _adapter.CreateRoom(new NetworkRoomSettings());
            _adapter.LeaveRoom();
            Assert.AreEqual(1, _adapter.LeaveRoomCalls);
        }

        // ── Player management ────────────────────────────────────────

        [Test]
        public void UpdateLocalPlayer_StoresData()
        {
            var data = new NetworkPlayerData { ActorId = 1, PlayerName = "Test" };
            _adapter.UpdateLocalPlayer(data);

            var retrieved = _adapter.GetPlayer(1);
            Assert.IsNotNull(retrieved);
            Assert.AreEqual("Test", retrieved.PlayerName);
        }

        [Test]
        public void GetPlayers_ReturnsAll()
        {
            _adapter.UpdateLocalPlayer(new NetworkPlayerData { ActorId = 1 });
            _adapter.UpdateLocalPlayer(new NetworkPlayerData { ActorId = 2 });

            var players = _adapter.GetPlayers();
            Assert.AreEqual(2, players.Count);
        }

        [Test]
        public void GetPlayer_NotFound_ReturnsNull()
        {
            Assert.IsNull(_adapter.GetPlayer(99));
        }

        // ── Reset ────────────────────────────────────────────────────

        [Test]
        public void Reset_ClearsEverything()
        {
            _adapter.CreateRoom(new NetworkRoomSettings());
            _adapter.UpdateLocalPlayer(new NetworkPlayerData { ActorId = 1 });
            _adapter.SendToAll("test", new byte[0], DeliveryMode.Reliable);

            _adapter.Reset();

            Assert.AreEqual(ConnectionState.Disconnected, _adapter.State);
            Assert.IsNull(_adapter.GetCurrentRoom());
            Assert.AreEqual(0, _adapter.SentMessages.Count);
        }
    }
}
