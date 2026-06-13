// ============================================================================
// HostAuthorityGuardTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for HostAuthorityGuard (ADR-0003).
// Uses MockNetworkAdapter to test without PUN2 dependency.
// Run via Unity Test Runner (EditMode).
// ============================================================================

using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using LastMetro.Network;

namespace LastMetro.Tests
{
    // ====================================================================
    // Mock Network Adapter for testing
    // ====================================================================

    /// <summary>
    /// Mock INetworkAdapter for unit testing HostAuthorityGuard.
    /// Records RPC calls for verification.
    /// </summary>
    public class MockNetworkAdapter : INetworkAdapter
    {
        public bool IsHost { get; set; }
        public bool IsConnected { get; set; } = true;
        public int LocalActorId { get; set; } = 1;

        /// <summary>Recorded RPC calls: (rpcName, target, parameters).</summary>
        public List<(string rpcName, RPCSendTarget target, object[] parameters)> RPCCalls { get; }
            = new List<(string, RPCSendTarget, object[])>();

        public void SendRPC(string rpcName, RPCSendTarget target, params object[] parameters)
        {
            RPCCalls.Add((rpcName, target, parameters));
        }

        public void ClearRecordedCalls()
        {
            RPCCalls.Clear();
        }
    }

    [TestFixture]
    public class HostAuthorityGuardTests
    {
        private MockNetworkAdapter _adapter;

        [SetUp]
        public void SetUp()
        {
            _adapter = new MockNetworkAdapter();
        }

        // ----------------------------------------------------------------
        // TC-01: ExecuteOnHost — executes on Host
        // ----------------------------------------------------------------

        [Test]
        public void ExecuteOnHost_OnHost_ExecutesAction()
        {
            _adapter.IsHost = true;
            bool executed = false;

            HostAuthorityGuard.ExecuteOnHost(_adapter, () => executed = true, "TestOp");

            Assert.IsTrue(executed, "Action should execute on Host");
        }

        [Test]
        public void ExecuteOnHost_OnHost_ReturnsTrue()
        {
            _adapter.IsHost = true;

            bool result = HostAuthorityGuard.ExecuteOnHost(_adapter, () => { }, "TestOp");

            Assert.IsTrue(result, "Should return true on Host");
        }

        // ----------------------------------------------------------------
        // TC-02: ExecuteOnHost — blocks on Client
        // ----------------------------------------------------------------

        [Test]
        public void ExecuteOnHost_OnClient_DoesNotExecute()
        {
            _adapter.IsHost = false;
            bool executed = false;

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("TestOp.*Client.*blocked"));
            HostAuthorityGuard.ExecuteOnHost(_adapter, () => executed = true, "TestOp");

            Assert.IsFalse(executed, "Action should NOT execute on Client");
        }

        [Test]
        public void ExecuteOnHost_OnClient_ReturnsFalse()
        {
            _adapter.IsHost = false;

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(".*"));
            bool result = HostAuthorityGuard.ExecuteOnHost(_adapter, () => { }, "TestOp");

            Assert.IsFalse(result, "Should return false on Client");
        }

        // ----------------------------------------------------------------
        // TC-03: RequestFromClient — sends RPC on Client
        // ----------------------------------------------------------------

        [Test]
        public void RequestFromClient_OnClient_SendsRPC()
        {
            _adapter.IsHost = false;

            HostAuthorityGuard.RequestFromClient(_adapter, "RPC_Test", "arg1", 42);

            Assert.AreEqual(1, _adapter.RPCCalls.Count, "Should send 1 RPC");
            Assert.AreEqual("RPC_Test", _adapter.RPCCalls[0].rpcName);
            Assert.AreEqual(RPCSendTarget.MasterClient, _adapter.RPCCalls[0].target);
        }

        // ----------------------------------------------------------------
        // TC-04: RequestFromClient — local execution on Host
        // ----------------------------------------------------------------

        [Test]
        public void RequestFromClient_OnHost_DoesNotSendRPC()
        {
            _adapter.IsHost = true;

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("RPC_Test.*Host.*local"));
            HostAuthorityGuard.RequestFromClient(_adapter, "RPC_Test", "arg1");

            Assert.AreEqual(0, _adapter.RPCCalls.Count,
                "Should NOT send RPC when already on Host");
        }

        // ----------------------------------------------------------------
        // TC-05: BroadcastFromHost — broadcasts on Host
        // ----------------------------------------------------------------

        [Test]
        public void BroadcastFromHost_OnHost_SendsRPC()
        {
            _adapter.IsHost = true;

            bool result = HostAuthorityGuard.BroadcastFromHost(_adapter, "RPC_Broadcast", "data");

            Assert.IsTrue(result, "Should return true on Host");
            Assert.AreEqual(1, _adapter.RPCCalls.Count);
            Assert.AreEqual("RPC_Broadcast", _adapter.RPCCalls[0].rpcName);
            Assert.AreEqual(RPCSendTarget.All, _adapter.RPCCalls[0].target);
        }

        // ----------------------------------------------------------------
        // TC-06: BroadcastFromHost — blocks on Client
        // ----------------------------------------------------------------

        [Test]
        public void BroadcastFromHost_OnClient_DoesNotSend()
        {
            _adapter.IsHost = false;

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("RPC_Broadcast.*Client.*blocked"));
            bool result = HostAuthorityGuard.BroadcastFromHost(_adapter, "RPC_Broadcast", "data");

            Assert.IsFalse(result, "Should return false on Client");
            Assert.AreEqual(0, _adapter.RPCCalls.Count,
                "Should NOT send RPC on Client");
        }

        // ----------------------------------------------------------------
        // TC-07: ExecuteOnHost — passes through action parameters
        // ----------------------------------------------------------------

        [Test]
        public void ExecuteOnHost_PassesThroughParameters()
        {
            _adapter.IsHost = true;
            int capturedValue = 0;

            HostAuthorityGuard.ExecuteOnHost(_adapter, () => capturedValue = 42, "TestOp");

            Assert.AreEqual(42, capturedValue);
        }

        // ----------------------------------------------------------------
        // TC-08: RequestFromClient — passes RPC parameters correctly
        // ----------------------------------------------------------------

        [Test]
        public void RequestFromClient_PassesParameters()
        {
            _adapter.IsHost = false;

            HostAuthorityGuard.RequestFromClient(_adapter, "RPC_Test", "hello", 123, true);

            var args = _adapter.RPCCalls[0].parameters;
            Assert.AreEqual(3, args.Length);
            Assert.AreEqual("hello", args[0]);
            Assert.AreEqual(123, args[1]);
            Assert.AreEqual(true, args[2]);
        }
    }
}
