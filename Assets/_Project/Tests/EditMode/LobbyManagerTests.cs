// ============================================================================
// LobbyManagerTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for LobbyManager core logic.
// Uses MockNetworkAdapter + MockNetworkManager for testability.
// Run via Unity Test Runner (EditMode).
// ============================================================================

using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using System.Text.RegularExpressions;
using LastMetro.Lobby;
using LastMetro.Network;
using LastMetro.Foundation;
using LastMetro.Events.Lobby;

namespace LastMetro.Tests
{
    // ====================================================================
    // Mock Network Manager for LobbyManager tests
    // ====================================================================

    public class MockNetworkManager : INetworkManager
    {
        public bool IsConnected { get; set; } = true;
        public bool IsInRoom { get; set; }
        public bool IsHost { get; set; } = true;
        public int LocalActorId { get; set; } = 1;
        public string LocalPlayerName { get; set; } = "TestPlayer";
        public int PlayerCount { get; set; } = 1;

        public void Connect() { }
        public void Disconnect() { }
        public void CreateRoom(string roomName, RoomOptions options = null) { IsInRoom = true; }
        public void JoinRoom(string roomName) { IsInRoom = true; }
        public void JoinRandomRoom() { }
        public void LeaveRoom() { IsInRoom = false; }
        public void SetRoomProperty(string key, object value) { }
        public T GetRoomProperty<T>(string key, T defaultValue = default) => defaultValue;
        public void SetPlayerProperty(int actorId, string key, object value) { }
        public T GetPlayerProperty<T>(int actorId, string key, T defaultValue = default) => defaultValue;
    }

    [TestFixture]
    public class LobbyManagerTests
    {
        private GameObject _go;
        private LobbyManager _lobby;
        private MockNetworkAdapter _adapter;
        private MockNetworkManager _networkManager;

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
            _go = new GameObject("LobbyManager");
            _lobby = _go.AddComponent<LobbyManager>();
            _adapter = new MockNetworkAdapter { IsHost = true };
            _networkManager = new MockNetworkManager { IsHost = true };
            _lobby.Initialize(_adapter, _networkManager);
        }

        [TearDown]
        public void TearDown()
        {
            if (_go != null)
                Object.DestroyImmediate(_go);
        }

        private LobbyRoomConfig CreateConfig(string name = "TestRoom", string password = "")
        {
            var config = ScriptableObject.CreateInstance<LobbyRoomConfig>();
            config.RoomName = name;
            config.Password = password;
            return config;
        }

        // ----------------------------------------------------------------
        // Room Creation
        // ----------------------------------------------------------------

        [Test]
        public void CreateRoom_ValidName_EntersLobby()
        {
            var config = CreateConfig("地铁_7B");

            _lobby.CreateRoom(config);

            Assert.IsTrue(_lobby.IsInLobby);
        }

        [Test]
        public void CreateRoom_InvalidName_DoesNotEnter()
        {
            var config = CreateRoomConfig_Invalid();

            LogAssert.Expect(LogType.Error, new Regex("CreateRoom failed.*"));
            _lobby.CreateRoom(config);

            Assert.IsFalse(_lobby.IsInLobby);
        }

        [Test]
        public void CreateRoom_SetsIsHost()
        {
            var config = CreateConfig();

            _lobby.CreateRoom(config);

            Assert.IsTrue(_lobby.IsHost);
        }

        [Test]
        public void CreateRoom_PublishesLobbyEnteredEvent()
        {
            var config = CreateConfig("TestRoom");
            LobbyEnteredEvent received = default;
            EventBus.Subscribe<LobbyEnteredEvent>(evt => received = evt);

            _lobby.CreateRoom(config);

            Assert.AreEqual("TestRoom", received.RoomName);
            Assert.IsTrue(received.IsHost);
        }

        // ----------------------------------------------------------------
        // Room Join
        // ----------------------------------------------------------------

        [Test]
        public void JoinRoom_ValidName_EntersLobby()
        {
            _lobby.JoinRoom("TestRoom");

            Assert.IsTrue(_lobby.IsInLobby);
        }

        [Test]
        public void JoinRoom_InvalidName_DoesNotEnter()
        {
            LogAssert.Expect(LogType.Error, new Regex("JoinRoom failed.*"));
            _lobby.JoinRoom("Invalid@Name");

            Assert.IsFalse(_lobby.IsInLobby);
        }

        [Test]
        public void JoinRoom_SetsNotHost()
        {
            _lobby.JoinRoom("TestRoom", "");

            Assert.IsFalse(_lobby.IsHost);
        }

        // ----------------------------------------------------------------
        // Room Leave
        // ----------------------------------------------------------------

        [Test]
        public void LeaveRoom_ExitsLobby()
        {
            _lobby.CreateRoom(CreateConfig());
            _lobby.LeaveRoom();

            Assert.IsFalse(_lobby.IsInLobby);
        }

        [Test]
        public void LeaveRoom_PublishesLobbyExitedEvent()
        {
            _lobby.CreateRoom(CreateConfig());
            bool eventFired = false;
            EventBus.Subscribe<LobbyExitedEvent>(_ => eventFired = true);

            _lobby.LeaveRoom();

            Assert.IsTrue(eventFired);
        }

        // ----------------------------------------------------------------
        // Ready State
        // ----------------------------------------------------------------

        [Test]
        public void ToggleReady_TogglesState()
        {
            _lobby.CreateRoom(CreateConfig());

            Assert.IsFalse(_lobby.IsLocalReady);

            _lobby.ToggleReady();
            Assert.IsTrue(_lobby.IsLocalReady);

            _lobby.ToggleReady();
            Assert.IsFalse(_lobby.IsLocalReady);
        }

        [Test]
        public void ToggleReady_PublishesEvent()
        {
            _lobby.CreateRoom(CreateConfig());
            PlayerReadyChangedEvent received = default;
            EventBus.Subscribe<PlayerReadyChangedEvent>(evt => received = evt);

            _lobby.ToggleReady();

            Assert.IsTrue(received.IsReady);
        }

        [Test]
        public void ToggleReady_DoesNothing_WhenNotInLobby()
        {
            _lobby.ToggleReady();

            Assert.IsFalse(_lobby.IsLocalReady);
        }

        // ----------------------------------------------------------------
        // CanStart
        // ----------------------------------------------------------------

        [Test]
        public void CanStart_RequiresMinPlayers()
        {
            var config = CreateConfig();
            // Default: 1 player, min 2
            _lobby.CreateRoom(config);

            Assert.IsFalse(_lobby.CanStart);
        }

        // ----------------------------------------------------------------
        // Countdown
        // ----------------------------------------------------------------

        [Test]
        public void StartCountdown_WhenCannotStart_DoesNothing()
        {
            _lobby.CreateRoom(CreateConfig());

            LogAssert.Expect(LogType.Warning, new Regex("Cannot start.*"));
            _lobby.StartCountdown();

            Assert.IsFalse(_lobby.IsCountdownActive);
        }

        // ----------------------------------------------------------------
        // Kick
        // ----------------------------------------------------------------

        [Test]
        public void KickPlayer_WhenNotHost_DoesNothing()
        {
            _adapter.IsHost = false;
            _networkManager.IsHost = false;
            _lobby.JoinRoom("TestRoom");

            _lobby.KickPlayer(2, "test");

            // Should not crash
        }

        [Test]
        public void KickPlayer_WhenNotInLobby_DoesNothing()
        {
            _lobby.KickPlayer(2, "test");

            // Should not crash
        }

        // ----------------------------------------------------------------
        // Helpers
        // ----------------------------------------------------------------

        private LobbyRoomConfig CreateRoomConfig_Invalid()
        {
            var config = ScriptableObject.CreateInstance<LobbyRoomConfig>();
            config.RoomName = "Invalid@Name";
            return config;
        }
    }
}
