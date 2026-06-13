// ============================================================================
// NetworkConstantsTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for network constant definitions (ADR-0003, ADR-0013).
// Verifies: key values match ADR, no duplicates, naming conventions.
// Run via Unity Test Runner (EditMode).
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using LastMetro.Network;

namespace LastMetro.Tests
{
    [TestFixture]
    public class NetworkConstantsTests
    {
        // ----------------------------------------------------------------
        // TC-01: RoomPropertyKeys values match ADR-0003
        // ----------------------------------------------------------------

        [Test]
        public void RoomPropertyKeys_MatchADR()
        {
            Assert.AreEqual("gs", RoomPropertyKeys.GameState);
            Assert.AreEqual("as", RoomPropertyKeys.AnomalyState);
            Assert.AreEqual("sid", RoomPropertyKeys.StationId);
            Assert.AreEqual("diff", RoomPropertyKeys.Difficulty);
            Assert.AreEqual("gst", RoomPropertyKeys.GameStartTime);
            Assert.AreEqual("seed", RoomPropertyKeys.RunSeed);
        }

        // ----------------------------------------------------------------
        // TC-02: PlayerPropertyKeys values match ADR-0003
        // ----------------------------------------------------------------

        [Test]
        public void PlayerPropertyKeys_MatchADR()
        {
            Assert.AreEqual("pn", PlayerPropertyKeys.PlayerName);
            Assert.AreEqual("rdy", PlayerPropertyKeys.IsReady);
            Assert.AreEqual("san", PlayerPropertyKeys.Sanity);
            Assert.AreEqual("alive", PlayerPropertyKeys.IsAlive);
            Assert.AreEqual("inv", PlayerPropertyKeys.InventorySlots);
            Assert.AreEqual("rid", PlayerPropertyKeys.CurrentRoomId);
        }

        // ----------------------------------------------------------------
        // TC-03: NetworkRPCs values match ADR-0003
        // ----------------------------------------------------------------

        [Test]
        public void NetworkRPCs_MatchADR()
        {
            // Room Management
            Assert.AreEqual("RPC_PlayerReady", NetworkRPCs.PlayerReady);
            Assert.AreEqual("RPC_GameStart", NetworkRPCs.GameStart);
            Assert.AreEqual("RPC_GameEnd", NetworkRPCs.GameEnd);

            // Game State
            Assert.AreEqual("RPC_StateChange", NetworkRPCs.StateChange);
            Assert.AreEqual("RPC_AnomalySwitch", NetworkRPCs.AnomalySwitch);
            Assert.AreEqual("RPC_AnomalySwitchComplete", NetworkRPCs.AnomalySwitchComplete);

            // Item Operations
            Assert.AreEqual("RPC_RequestPickup", NetworkRPCs.RequestPickup);
            Assert.AreEqual("RPC_ConfirmPickup", NetworkRPCs.ConfirmPickup);
            Assert.AreEqual("RPC_DenyPickup", NetworkRPCs.DenyPickup);
            Assert.AreEqual("RPC_RequestUseItem", NetworkRPCs.RequestUseItem);
            Assert.AreEqual("RPC_ConfirmUseItem", NetworkRPCs.ConfirmUseItem);
            Assert.AreEqual("RPC_DropItem", NetworkRPCs.DropItem);

            // Entity Events
            Assert.AreEqual("RPC_EntityAttack", NetworkRPCs.EntityAttack);
            Assert.AreEqual("RPC_EntityStateChange", NetworkRPCs.EntityStateChange);

            // Player Events
            Assert.AreEqual("RPC_PlayerDamaged", NetworkRPCs.PlayerDamaged);
            Assert.AreEqual("RPC_PlayerDeath", NetworkRPCs.PlayerDeath);
            Assert.AreEqual("RPC_PlayerSanityChange", NetworkRPCs.PlayerSanityChange);

            // Reconnection
            Assert.AreEqual("RPC_RequestGameState", NetworkRPCs.RequestGameState);
            Assert.AreEqual("RPC_GameStateSnapshot", NetworkRPCs.GameStateSnapshot);
        }

        // ----------------------------------------------------------------
        // TC-04: No duplicate keys across RoomPropertyKeys + PlayerPropertyKeys
        // ----------------------------------------------------------------

        [Test]
        public void PropertyKeys_NoDuplicates()
        {
            var roomKeys = GetStringConstants(typeof(RoomPropertyKeys));
            var playerKeys = GetStringConstants(typeof(PlayerPropertyKeys));

            var allKeys = roomKeys.Concat(playerKeys).ToList();
            var distinct = allKeys.Distinct().ToList();

            Assert.AreEqual(allKeys.Count, distinct.Count,
                $"Duplicate property key found: {string.Join(", ", allKeys.GroupBy(k => k).Where(g => g.Count() > 1).Select(g => g.Key))}");
        }

        // ----------------------------------------------------------------
        // TC-05: All RPC names start with "RPC_"
        // ----------------------------------------------------------------

        [Test]
        public void NetworkRPCs_AllStartWithRPCPrefix()
        {
            var rpcValues = GetStringConstants(typeof(NetworkRPCs));

            foreach (var rpc in rpcValues)
            {
                Assert.IsTrue(rpc.StartsWith("RPC_"),
                    $"RPC '{rpc}' must start with 'RPC_' prefix");
            }
        }

        // ----------------------------------------------------------------
        // TC-06: No duplicate RPC names
        // ----------------------------------------------------------------

        [Test]
        public void NetworkRPCs_NoDuplicates()
        {
            var rpcValues = GetStringConstants(typeof(NetworkRPCs));
            var distinct = rpcValues.Distinct().ToList();

            Assert.AreEqual(rpcValues.Count, distinct.Count,
                $"Duplicate RPC name found: {string.Join(", ", rpcValues.GroupBy(r => r).Where(g => g.Count() > 1).Select(g => g.Key))}");
        }

        // ----------------------------------------------------------------
        // TC-07: RoomPropertyKeys has 6 entries
        // ----------------------------------------------------------------

        [Test]
        public void RoomPropertyKeys_Has6Entries()
        {
            var keys = GetStringConstants(typeof(RoomPropertyKeys));
            Assert.AreEqual(6, keys.Count,
                $"RoomPropertyKeys should have 6 entries, found {keys.Count}");
        }

        // ----------------------------------------------------------------
        // TC-08: PlayerPropertyKeys has 6 entries
        // ----------------------------------------------------------------

        [Test]
        public void PlayerPropertyKeys_Has6Entries()
        {
            var keys = GetStringConstants(typeof(PlayerPropertyKeys));
            Assert.AreEqual(6, keys.Count,
                $"PlayerPropertyKeys should have 6 entries, found {keys.Count}");
        }

        // ----------------------------------------------------------------
        // TC-09: NetworkRPCs has 19 entries
        // ----------------------------------------------------------------

        [Test]
        public void NetworkRPCs_Has19Entries()
        {
            var rpcs = GetStringConstants(typeof(NetworkRPCs));
            Assert.AreEqual(19, rpcs.Count,
                $"NetworkRPCs should have 19 entries, found {rpcs.Count}");
        }

        // ----------------------------------------------------------------
        // TC-10: All property keys are 2-3 characters (bandwidth efficiency)
        // ----------------------------------------------------------------

        [Test]
        public void PropertyKeys_Are2To3Chars()
        {
            var roomKeys = GetStringConstants(typeof(RoomPropertyKeys));
            var playerKeys = GetStringConstants(typeof(PlayerPropertyKeys));

            foreach (var key in roomKeys.Concat(playerKeys))
            {
                Assert.GreaterOrEqual(key.Length, 2,
                    $"Key '{key}' must be at least 2 chars");
                Assert.LessOrEqual(key.Length, 3,
                    $"Key '{key}' must be at most 3 chars for bandwidth efficiency");
            }
        }

        // ----------------------------------------------------------------
        // Helper: Get all string constants from a static class
        // ----------------------------------------------------------------

        private static List<string> GetStringConstants(Type type)
        {
            return type.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Where(f => f.IsLiteral && f.FieldType == typeof(string))
                .Select(f => (string)f.GetValue(null))
                .ToList();
        }
    }
}
