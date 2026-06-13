// ============================================================================
// NetworkEventTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for network event struct definitions (ADR-0003).
// Verifies: readonly, existence, construction, EventBus integration.
// Run via Unity Test Runner (EditMode).
// ============================================================================

using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using LastMetro.Events;
using LastMetro.Events.Network;
using LastMetro.Foundation;

namespace LastMetro.Tests
{
    [TestFixture]
    public class NetworkEventTests
    {
        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
        }

        // All 13 network event types
        private static readonly Type[] NetworkEventTypes = new[]
        {
            typeof(NetworkRoomJoinedEvent),
            typeof(NetworkRoomLeftEvent),
            typeof(NetworkPlayerJoinedEvent),
            typeof(NetworkPlayerLeftEvent),
            typeof(NetworkHostMigratedEvent),
            typeof(NetworkGameStateChangedEvent),
            typeof(NetworkAnomalyStateChangedEvent),
            typeof(NetworkStationChangedEvent),
            typeof(NetworkPlayerSanityChangedEvent),
            typeof(NetworkPlayerAliveChangedEvent),
            typeof(NetworkDisconnectedEvent),
            typeof(NetworkConnectedEvent)
        };

        // ----------------------------------------------------------------
        // TC-01: All 12 network event types exist
        // ----------------------------------------------------------------

        [Test]
        public void AllNetworkEventTypes_Exist()
        {
            Assert.AreEqual(12, NetworkEventTypes.Length,
                "Should have 12 network event types");

            foreach (var type in NetworkEventTypes)
            {
                Assert.IsNotNull(type, $"{type.Name} should exist");
                Assert.IsTrue(type.IsValueType, $"{type.Name} must be a struct");
            }
        }

        // ----------------------------------------------------------------
        // TC-02: All structs are readonly
        // ----------------------------------------------------------------

        [Test]
        public void AllNetworkEventStructs_AreReadonly()
        {
            foreach (var type in NetworkEventTypes)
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
        // TC-03: Naming convention — all end with "Event"
        // ----------------------------------------------------------------

        [Test]
        public void AllNetworkEventStructs_EndWithEvent()
        {
            foreach (var type in NetworkEventTypes)
            {
                Assert.IsTrue(type.Name.EndsWith("Event"),
                    $"{type.Name} must end with 'Event'");
            }
        }

        // ----------------------------------------------------------------
        // TC-04: NetworkRoomJoinedEvent construction
        // ----------------------------------------------------------------

        [Test]
        public void NetworkRoomJoinedEvent_ConstructsCorrectly()
        {
            var evt = new NetworkRoomJoinedEvent("RoomAlpha", 3);

            Assert.AreEqual("RoomAlpha", evt.RoomName);
            Assert.AreEqual(3, evt.PlayerCount);
        }

        // ----------------------------------------------------------------
        // TC-05: NetworkRoomLeftEvent is empty struct
        // ----------------------------------------------------------------

        [Test]
        public void NetworkRoomLeftEvent_IsEmptyStruct()
        {
            var evt = new NetworkRoomLeftEvent();
            var fields = typeof(NetworkRoomLeftEvent)
                .GetFields(BindingFlags.Public | BindingFlags.Instance);

            Assert.AreEqual(0, fields.Length,
                "NetworkRoomLeftEvent should have no fields");
        }

        // ----------------------------------------------------------------
        // TC-06: NetworkPlayerJoinedEvent construction
        // ----------------------------------------------------------------

        [Test]
        public void NetworkPlayerJoinedEvent_ConstructsCorrectly()
        {
            var evt = new NetworkPlayerJoinedEvent(42, "Player1");

            Assert.AreEqual(42, evt.ActorId);
            Assert.AreEqual("Player1", evt.PlayerName);
        }

        // ----------------------------------------------------------------
        // TC-07: NetworkPlayerLeftEvent construction
        // ----------------------------------------------------------------

        [Test]
        public void NetworkPlayerLeftEvent_ConstructsCorrectly()
        {
            var evt = new NetworkPlayerLeftEvent(7, "Leaver");

            Assert.AreEqual(7, evt.ActorId);
            Assert.AreEqual("Leaver", evt.PlayerName);
        }

        // ----------------------------------------------------------------
        // TC-08: NetworkHostMigratedEvent construction
        // ----------------------------------------------------------------

        [Test]
        public void NetworkHostMigratedEvent_ConstructsCorrectly()
        {
            var evt = new NetworkHostMigratedEvent(2, "NewHost");

            Assert.AreEqual(2, evt.NewHostActorId);
            Assert.AreEqual("NewHost", evt.NewHostName);
        }

        // ----------------------------------------------------------------
        // TC-09: NetworkGameStateChangedEvent construction
        // ----------------------------------------------------------------

        [Test]
        public void NetworkGameStateChangedEvent_ConstructsCorrectly()
        {
            var evt = new NetworkGameStateChangedEvent(GameState.Playing);

            Assert.AreEqual(GameState.Playing, evt.NewState);
        }

        // ----------------------------------------------------------------
        // TC-10: NetworkAnomalyStateChangedEvent construction
        // ----------------------------------------------------------------

        [Test]
        public void NetworkAnomalyStateChangedEvent_ConstructsCorrectly()
        {
            var evt = new NetworkAnomalyStateChangedEvent(AnomalyState.Abnormal);

            Assert.AreEqual(AnomalyState.Abnormal, evt.NewState);
        }

        // ----------------------------------------------------------------
        // TC-11: NetworkStationChangedEvent construction
        // ----------------------------------------------------------------

        [Test]
        public void NetworkStationChangedEvent_ConstructsCorrectly()
        {
            var evt = new NetworkStationChangedEvent("station_03");

            Assert.AreEqual("station_03", evt.StationId);
        }

        // ----------------------------------------------------------------
        // TC-12: NetworkPlayerSanityChangedEvent construction
        // ----------------------------------------------------------------

        [Test]
        public void NetworkPlayerSanityChangedEvent_ConstructsCorrectly()
        {
            var evt = new NetworkPlayerSanityChangedEvent(3, 72.5f);

            Assert.AreEqual(3, evt.ActorId);
            Assert.AreEqual(72.5f, evt.Sanity, 0.001f);
        }

        // ----------------------------------------------------------------
        // TC-13: NetworkPlayerAliveChangedEvent construction
        // ----------------------------------------------------------------

        [Test]
        public void NetworkPlayerAliveChangedEvent_ConstructsCorrectly()
        {
            var alive = new NetworkPlayerAliveChangedEvent(1, true);
            var dead = new NetworkPlayerAliveChangedEvent(2, false);

            Assert.AreEqual(1, alive.ActorId);
            Assert.IsTrue(alive.IsAlive);
            Assert.AreEqual(2, dead.ActorId);
            Assert.IsFalse(dead.IsAlive);
        }

        // ----------------------------------------------------------------
        // TC-14: NetworkDisconnectedEvent construction
        // ----------------------------------------------------------------

        [Test]
        public void NetworkDisconnectedEvent_ConstructsCorrectly()
        {
            var evt = new NetworkDisconnectedEvent("Timeout");

            Assert.AreEqual("Timeout", evt.Cause);
        }

        // ----------------------------------------------------------------
        // TC-15: NetworkConnectedEvent is empty struct
        // ----------------------------------------------------------------

        [Test]
        public void NetworkConnectedEvent_IsEmptyStruct()
        {
            var evt = new NetworkConnectedEvent();
            var fields = typeof(NetworkConnectedEvent)
                .GetFields(BindingFlags.Public | BindingFlags.Instance);

            Assert.AreEqual(0, fields.Length,
                "NetworkConnectedEvent should have no fields");
        }

        // ----------------------------------------------------------------
        // TC-16: EventBus integration — publish/subscribe works
        // ----------------------------------------------------------------

        [Test]
        public void EventBus_PublishSubscribe_NetworkEvents()
        {
            int callCount = 0;
            NetworkRoomJoinedEvent received = default;

            EventBus.Subscribe<NetworkRoomJoinedEvent>(evt =>
            {
                callCount++;
                received = evt;
            });

            EventBus.Publish(new NetworkRoomJoinedEvent("TestRoom", 4));

            Assert.AreEqual(1, callCount);
            Assert.AreEqual("TestRoom", received.RoomName);
            Assert.AreEqual(4, received.PlayerCount);
        }

        [Test]
        public void EventBus_PublishSubscribe_EmptyNetworkEvent()
        {
            int callCount = 0;

            EventBus.Subscribe<NetworkConnectedEvent>(_ => callCount++);
            EventBus.Publish(new NetworkConnectedEvent());

            Assert.AreEqual(1, callCount);
        }

        // ----------------------------------------------------------------
        // TC-17: All network event types are in LastMetro.Events.Network
        // ----------------------------------------------------------------

        [Test]
        public void AllNetworkEvents_InCorrectNamespace()
        {
            foreach (var type in NetworkEventTypes)
            {
                Assert.AreEqual("LastMetro.Events.Network", type.Namespace,
                    $"{type.Name} must be in LastMetro.Events.Network namespace");
            }
        }
    }
}
