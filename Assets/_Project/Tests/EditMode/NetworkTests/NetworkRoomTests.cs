// ============================================================================
// NetworkRoomTests.cs — Last Metro Tests
// ============================================================================
// Tests for NetworkRoom, NetworkRoomSettings, and NetworkRoomPlayer
// data structures.
// ============================================================================

using NUnit.Framework;
using LastMetro.Network;

namespace LastMetro.Tests.EditMode.NetworkTests
{
    [TestFixture]
    public class NetworkRoomTests
    {
        [Test]
        public void NetworkRoomSettings_Defaults()
        {
            var settings = new NetworkRoomSettings();
            Assert.AreEqual(4, settings.MaxPlayers);
            Assert.AreEqual(GameMode.Cooperative, settings.Mode);
            Assert.IsNull(settings.Password);
            Assert.IsTrue(settings.IsVisible);
            Assert.AreEqual(1f, settings.PlayerSpeedMultiplier, 0.01f);
        }

        [Test]
        public void NetworkRoom_PlayerCount()
        {
            var room = CreateRoom(3);
            Assert.AreEqual(3, room.PlayerCount);
        }

        [Test]
        public void NetworkRoom_AllReady_True()
        {
            var room = CreateRoom(2);
            room.Players[0].IsReady = true;
            room.Players[1].IsReady = true;
            Assert.IsTrue(room.AllReady);
        }

        [Test]
        public void NetworkRoom_AllReady_False()
        {
            var room = CreateRoom(2);
            room.Players[0].IsReady = true;
            room.Players[1].IsReady = false;
            Assert.IsFalse(room.AllReady);
        }

        [Test]
        public void NetworkRoom_AllReady_EmptyRoom()
        {
            var room = new NetworkRoom { Settings = new NetworkRoomSettings() };
            Assert.IsFalse(room.AllReady);
        }

        [Test]
        public void NetworkRoom_IsFull()
        {
            var room = CreateRoom(4);
            room.Settings.MaxPlayers = 4;
            Assert.IsTrue(room.IsFull);
        }

        [Test]
        public void NetworkRoom_IsFull_False()
        {
            var room = CreateRoom(2);
            room.Settings.MaxPlayers = 4;
            Assert.IsFalse(room.IsFull);
        }

        [Test]
        public void NetworkRoom_GetPlayer_Exists()
        {
            var room = CreateRoom(2);
            Assert.IsNotNull(room.GetPlayer(1));
            Assert.AreEqual("Player1", room.GetPlayer(1).PlayerName);
        }

        [Test]
        public void NetworkRoom_GetPlayer_NotExists()
        {
            var room = CreateRoom(2);
            Assert.IsNull(room.GetPlayer(99));
        }

        [Test]
        public void NetworkRoom_GetHost()
        {
            var room = CreateRoom(2);
            room.Players[0].IsHost = true;
            var host = room.GetHost();
            Assert.IsNotNull(host);
            Assert.AreEqual(1, host.ActorId);
        }

        [Test]
        public void NetworkRoom_HasPlayer()
        {
            var room = CreateRoom(2);
            Assert.IsTrue(room.HasPlayer(1));
            Assert.IsTrue(room.HasPlayer(2));
            Assert.IsFalse(room.HasPlayer(3));
        }

        [Test]
        public void NetworkRoom_ToRoomInfo()
        {
            var room = CreateRoom(2);
            room.Settings.RoomName = "TestRoom";
            room.Settings.MaxPlayers = 4;
            room.Settings.Password = "secret";

            var info = room.ToRoomInfo();
            Assert.AreEqual("TestRoom", info.RoomName);
            Assert.AreEqual(2, info.PlayerCount);
            Assert.AreEqual(4, info.MaxPlayers);
            Assert.IsTrue(info.HasPassword);
        }

        [Test]
        public void NetworkRoom_ToRoomInfo_NoPassword()
        {
            var room = CreateRoom(1);
            room.Settings.Password = null;
            var info = room.ToRoomInfo();
            Assert.IsFalse(info.HasPassword);
        }

        [Test]
        public void NetworkRoomPlayer_Flags()
        {
            var player = new NetworkRoomPlayer { ActorId = 1 };
            Assert.IsFalse(player.IsReady);
            Assert.IsFalse(player.IsHost);
        }

        // ── Helpers ──────────────────────────────────────────────────

        private static NetworkRoom CreateRoom(int playerCount)
        {
            var room = new NetworkRoom
            {
                RoomId = "test_room",
                Settings = new NetworkRoomSettings()
            };
            for (int i = 1; i <= playerCount; i++)
            {
                room.Players.Add(new NetworkRoomPlayer
                {
                    ActorId = i,
                    PlayerName = $"Player{i}",
                    IsReady = false,
                    IsHost = false
                });
            }
            return room;
        }
    }
}
