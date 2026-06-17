// ============================================================================
// GameFlowManagerTests.cs — Last Metro Tests
// ============================================================================
// Tests for GameFlowManager: initialization, phase transitions,
// event routing, and subsystem coordination.
// ============================================================================

using System;
using NUnit.Framework;
using LastMetro.Audio;
using LastMetro.Core;
using LastMetro.Tests.EditMode.AudioTests;

namespace LastMetro.Tests.EditMode.GameFlowTests
{
    [TestFixture]
    public class GameFlowManagerTests
    {
        private GameFlowManager _flow;

        [SetUp]
        public void SetUp()
        {
            var ctx = new GameFlowContext
            {
                RunManager = new RunManager(),
                DifficultyManager = new DifficultyManager(),
                SanitySystem = new SanitySystem(1),
                TerrorDirector = new TerrorDirector(new MockAudioAdapter(), new AmbientManager(new MockAudioAdapter())),
                AmbientManager = new AmbientManager(new MockAudioAdapter()),
                StationRuntime = null,
                EntityManager = null,
                InventoryManager = null
            };
            _flow = new GameFlowManager(ctx);
        }

        [Test]
        public void InitialPhase_IsLobby()
        {
            Assert.AreEqual(RunPhase.Lobby, _flow.CurrentPhase);
        }

        [Test]
        public void IsInitialized_FalseBeforeInit()
        {
            Assert.IsFalse(_flow.IsInitialized);
        }

        [Test]
        public void Initialize_SetsInitialized()
        {
            _flow.Initialize();
            Assert.IsTrue(_flow.IsInitialized);
        }

        [Test]
        public void Initialize_DoubleCall_DoesNotCrash()
        {
            _flow.Initialize();
            _flow.Initialize();
            Assert.IsTrue(_flow.IsInitialized);
        }

        [Test]
        public void Cleanup_ClearsInitialized()
        {
            _flow.Initialize();
            _flow.Cleanup();
            Assert.IsFalse(_flow.IsInitialized);
        }

        [Test]
        public void Tick_BeforeInit_DoesNotCrash()
        {
            _flow.Tick(); // No-op
        }

        [Test]
        public void Constructor_NullContext_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new GameFlowManager(null));
        }

        [Test]
        public void Context_IsAccessible()
        {
            Assert.IsNotNull(_flow.Context);
            Assert.IsNotNull(_flow.Context.RunManager);
        }
    }
}
