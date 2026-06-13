// ============================================================================
// LobbyEventTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for lobby event structs and config.
// Run via Unity Test Runner (EditMode).
// ============================================================================

using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using LastMetro.Events.Lobby;
using LastMetro.Lobby;
using LastMetro.Network;
using LastMetro.Foundation;

namespace LastMetro.Tests
{
    [TestFixture]
    public class LobbyEventTests
    {
        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
        }

        // All 9 lobby event types
        private static readonly Type[] LobbyEventTypes = new[]
        {
            typeof(LobbyEnteredEvent),
            typeof(LobbyExitedEvent),
            typeof(PlayerReadyChangedEvent),
            typeof(CountdownStartedEvent),
            typeof(CountdownCancelledEvent),
            typeof(GameStartedEvent),
            typeof(PlayerKickedEvent),
            typeof(RoomClosedEvent),
            typeof(HostChangedEvent)
        };

        // ----------------------------------------------------------------
        // TC-01: All 9 lobby event types exist
        // ----------------------------------------------------------------

        [Test]
        public void AllLobbyEventTypes_Exist()
        {
            Assert.AreEqual(9, LobbyEventTypes.Length);

            foreach (var type in LobbyEventTypes)
            {
                Assert.IsNotNull(type);
                Assert.IsTrue(type.IsValueType, $"{type.Name} must be a struct");
            }
        }

        // ----------------------------------------------------------------
        // TC-02: All structs are readonly
        // ----------------------------------------------------------------

        [Test]
        public void AllLobbyEventStructs_AreReadonly()
        {
            foreach (var type in LobbyEventTypes)
            {
                var fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance);
                foreach (var field in fields)
                {
                    Assert.IsTrue(field.IsInitOnly,
                        $"{type.Name}.{field.Name} must be readonly");
                }
            }
        }

        // ----------------------------------------------------------------
        // TC-03~07: Event construction tests
        // ----------------------------------------------------------------

        [Test]
        public void LobbyEnteredEvent_ConstructsCorrectly()
        {
            var evt = new LobbyEnteredEvent("地铁_7B", true);
            Assert.AreEqual("地铁_7B", evt.RoomName);
            Assert.IsTrue(evt.IsHost);
        }

        [Test]
        public void LobbyExitedEvent_IsEmptyStruct()
        {
            var evt = new LobbyExitedEvent();
            var fields = typeof(LobbyExitedEvent)
                .GetFields(BindingFlags.Public | BindingFlags.Instance);
            Assert.AreEqual(0, fields.Length);
        }

        [Test]
        public void PlayerReadyChangedEvent_ConstructsCorrectly()
        {
            var evt = new PlayerReadyChangedEvent(3, true);
            Assert.AreEqual(3, evt.ActorId);
            Assert.IsTrue(evt.IsReady);
        }

        [Test]
        public void CountdownStartedEvent_ConstructsCorrectly()
        {
            var evt = new CountdownStartedEvent(5f);
            Assert.AreEqual(5f, evt.Duration, 0.001f);
        }

        [Test]
        public void CountdownCancelledEvent_ConstructsCorrectly()
        {
            var evt = new CountdownCancelledEvent("Player unready");
            Assert.AreEqual("Player unready", evt.Reason);
        }

        [Test]
        public void GameStartedEvent_ConstructsCorrectly()
        {
            var evt = new GameStartedEvent(12345, "station_01");
            Assert.AreEqual(12345, evt.RunSeed);
            Assert.AreEqual("station_01", evt.StationId);
        }

        [Test]
        public void PlayerKickedEvent_ConstructsCorrectly()
        {
            var evt = new PlayerKickedEvent(2, "AFK");
            Assert.AreEqual(2, evt.ActorId);
            Assert.AreEqual("AFK", evt.Reason);
        }

        [Test]
        public void RoomClosedEvent_IsEmptyStruct()
        {
            var evt = new RoomClosedEvent();
            var fields = typeof(RoomClosedEvent)
                .GetFields(BindingFlags.Public | BindingFlags.Instance);
            Assert.AreEqual(0, fields.Length);
        }

        [Test]
        public void HostChangedEvent_ConstructsCorrectly()
        {
            var evt = new HostChangedEvent(5);
            Assert.AreEqual(5, evt.NewHostActorId);
        }

        // ----------------------------------------------------------------
        // TC-08: EventBus integration
        // ----------------------------------------------------------------

        [Test]
        public void EventBus_PublishSubscribe_LobbyEvents()
        {
            int callCount = 0;
            LobbyEnteredEvent received = default;

            EventBus.Subscribe<LobbyEnteredEvent>(evt =>
            {
                callCount++;
                received = evt;
            });

            EventBus.Publish(new LobbyEnteredEvent("TestRoom", false));

            Assert.AreEqual(1, callCount);
            Assert.AreEqual("TestRoom", received.RoomName);
            Assert.IsFalse(received.IsHost);
        }

        // ----------------------------------------------------------------
        // TC-09: LobbyRoomConfig default values
        // ----------------------------------------------------------------

        [Test]
        public void LobbyRoomConfig_DefaultValues()
        {
            var config = ScriptableObject.CreateInstance<LobbyRoomConfig>();

            Assert.AreEqual("", config.RoomName);
            Assert.AreEqual("", config.Password);
            Assert.AreEqual(4, config.MaxPlayers);
            Assert.AreEqual(2, config.MinPlayersToStart);
            Assert.IsFalse(config.IsVisible);
            Assert.AreEqual(5f, config.LobbyCountdown, 0.001f);
            Assert.IsFalse(config.HasPassword);

            UnityEngine.Object.DestroyImmediate(config);
        }

        // ----------------------------------------------------------------
        // TC-10: LobbyRoomConfig validation
        // ----------------------------------------------------------------

        [Test]
        public void LobbyRoomConfig_ValidRoomNames()
        {
            Assert.IsTrue(LobbyRoomConfig.IsValidRoomName("地铁_7B"));
            Assert.IsTrue(LobbyRoomConfig.IsValidRoomName("Room1"));
            Assert.IsTrue(LobbyRoomConfig.IsValidRoomName("测试"));
            Assert.IsTrue(LobbyRoomConfig.IsValidRoomName("A"));
        }

        [Test]
        public void LobbyRoomConfig_InvalidRoomNames()
        {
            Assert.IsFalse(LobbyRoomConfig.IsValidRoomName(""));
            Assert.IsFalse(LobbyRoomConfig.IsValidRoomName(null));
            Assert.IsFalse(LobbyRoomConfig.IsValidRoomName("Room With Spaces"));
            Assert.IsFalse(LobbyRoomConfig.IsValidRoomName("Room@Special"));
            Assert.IsFalse(LobbyRoomConfig.IsValidRoomName("1234567890123")); // 13 chars
        }

        [Test]
        public void LobbyRoomConfig_PasswordValidation()
        {
            Assert.IsTrue(LobbyRoomConfig.IsValidPassword(""));
            Assert.IsTrue(LobbyRoomConfig.IsValidPassword(null));
            Assert.IsTrue(LobbyRoomConfig.IsValidPassword("12345678")); // 8 chars
            Assert.IsFalse(LobbyRoomConfig.IsValidPassword("123456789")); // 9 chars
        }

        // ----------------------------------------------------------------
        // TC-11: LobbyPlayerInfo construction
        // ----------------------------------------------------------------

        [Test]
        public void LobbyPlayerInfo_ConstructsCorrectly()
        {
            var info = new LobbyPlayerInfo(1, "Player1", true, false, 50);

            Assert.AreEqual(1, info.ActorId);
            Assert.AreEqual("Player1", info.PlayerName);
            Assert.IsTrue(info.IsReady);
            Assert.IsFalse(info.IsHost);
            Assert.AreEqual(50, info.Ping);
        }

        // ----------------------------------------------------------------
        // TC-12: NetworkRPCs lobby values
        // ----------------------------------------------------------------

        [Test]
        public void NetworkRPCs_LobbyRPCs_MatchADR()
        {
            Assert.AreEqual("RPC_LobbyCountdownStart", NetworkRPCs.LobbyCountdownStart);
            Assert.AreEqual("RPC_LobbyCountdownCancel", NetworkRPCs.LobbyCountdownCancel);
            Assert.AreEqual("RPC_KickPlayer", NetworkRPCs.KickPlayer);
        }

        // ----------------------------------------------------------------
        // TC-13: NetworkRPCs total count is now 22
        // ----------------------------------------------------------------

        [Test]
        public void NetworkRPCs_Has22Entries()
        {
            var rpcs = typeof(NetworkRPCs)
                .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Where(f => f.IsLiteral && f.FieldType == typeof(string))
                .ToList();

            Assert.AreEqual(22, rpcs.Count,
                $"NetworkRPCs should have 22 entries (19 + 3 lobby), found {rpcs.Count}");
        }
    }
}
