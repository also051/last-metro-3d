// ============================================================================
// FloorTransitionTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for FloorTransitionController.
// ============================================================================

using NUnit.Framework;
using System.Collections.Generic;
using LastMetro.Core;
using LastMetro.Events;
using LastMetro.Foundation;

namespace LastMetro.Tests
{
    [TestFixture]
    public class FloorTransitionTests
    {
        private FloorTransitionController _controller;
        private FloorManager _floorManager;
        private float _mockTime;
        private TestStationLifecycle _lifecycle;

        private class TestStationLifecycle : IStationLifecycle
        {
            public int TeardownCount;
            public int SetupCount;
            public FloorConfig LastSetupConfig;

            public void Teardown() { TeardownCount++; }
            public void Setup(FloorConfig config)
            {
                SetupCount++;
                LastSetupConfig = config;
            }
        }

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
            _mockTime = 0f;
            _floorManager = new FloorManager(() => _mockTime);
            _controller = new FloorTransitionController(_floorManager, () => _mockTime);
            _lifecycle = new TestStationLifecycle();
            _controller.SetStationLifecycle(_lifecycle);
        }

        // ----------------------------------------------------------------
        // TC-01: Initial state
        // ----------------------------------------------------------------

        [Test]
        public void InitialState_IsIdle()
        {
            Assert.AreEqual(TransitionState.Idle, _controller.State);
            Assert.IsFalse(_controller.IsTransitioning);
        }

        // ----------------------------------------------------------------
        // TC-02: BeginTransition starts
        // ----------------------------------------------------------------

        [Test]
        public void BeginTransition_StartsTransition()
        {
            _floorManager.Initialize(RunConfig.CreateStandard());

            Assert.IsTrue(_controller.BeginTransition());
            Assert.IsTrue(_controller.IsTransitioning);
            Assert.AreEqual(TransitionState.FadingOut, _controller.State);
        }

        [Test]
        public void BeginTransition_NotInitialized_ReturnsFalse()
        {
            Assert.IsFalse(_controller.BeginTransition());
        }

        // ----------------------------------------------------------------
        // TC-03: BeginTransition publishes fade event
        // ----------------------------------------------------------------

        [Test]
        public void BeginTransition_PublishesFadeEvent()
        {
            FadeRequestedEvent received = default;
            EventBus.Subscribe<FadeRequestedEvent>(e => received = e);

            _floorManager.Initialize(RunConfig.CreateStandard());
            _controller.BeginTransition();

            Assert.IsFalse(received.IsFadeIn); // Fade out
            Assert.AreEqual(1.0f, received.Duration, 0.01f);
        }

        // ----------------------------------------------------------------
        // TC-04: Tick progresses through states
        // ----------------------------------------------------------------

        [Test]
        public void Tick_ProgressesThroughStates()
        {
            _floorManager.Initialize(RunConfig.CreateStandard());
            _controller.BeginTransition();

            // Still fading out
            _mockTime = 0.5f;
            Assert.IsFalse(_controller.Tick());
            Assert.AreEqual(TransitionState.FadingOut, _controller.State);

            // Fade complete → transition
            _mockTime = 1.1f;
            Assert.IsFalse(_controller.Tick());

            // Now fading in
            Assert.AreEqual(TransitionState.FadingIn, _controller.State);

            // Fade in complete
            _mockTime = 2.2f;
            Assert.IsTrue(_controller.Tick());
            Assert.AreEqual(TransitionState.Complete, _controller.State);
        }

        // ----------------------------------------------------------------
        // TC-05: Tick calls lifecycle methods
        // ----------------------------------------------------------------

        [Test]
        public void Tick_CallsTeardownAndSetup()
        {
            _floorManager.Initialize(RunConfig.CreateStandard());
            _controller.BeginTransition();

            _mockTime = 1.1f;
            _controller.Tick();

            Assert.AreEqual(1, _lifecycle.TeardownCount);
            Assert.AreEqual(1, _lifecycle.SetupCount);
        }

        // ----------------------------------------------------------------
        // TC-06: Tick when not transitioning
        // ----------------------------------------------------------------

        [Test]
        public void Tick_NotTransitioning_ReturnsFalse()
        {
            Assert.IsFalse(_controller.Tick());
        }

        // ----------------------------------------------------------------
        // TC-07: ForceComplete
        // ----------------------------------------------------------------

        [Test]
        public void ForceComplete_StopsTransition()
        {
            _floorManager.Initialize(RunConfig.CreateStandard());
            _controller.BeginTransition();

            _controller.ForceComplete();

            Assert.IsFalse(_controller.IsTransitioning);
            Assert.AreEqual(TransitionState.Complete, _controller.State);
        }

        [Test]
        public void ForceComplete_NotTransitioning_NoOp()
        {
            _controller.ForceComplete();
            Assert.AreEqual(TransitionState.Idle, _controller.State);
        }

        // ----------------------------------------------------------------
        // TC-08: Cancel
        // ----------------------------------------------------------------

        [Test]
        public void Cancel_StopsTransition()
        {
            _floorManager.Initialize(RunConfig.CreateStandard());
            _controller.BeginTransition();

            _controller.Cancel();

            Assert.IsFalse(_controller.IsTransitioning);
            Assert.AreEqual(TransitionState.Idle, _controller.State);
        }

        // ----------------------------------------------------------------
        // TC-09: FadeDuration
        // ----------------------------------------------------------------

        [Test]
        public void FadeDuration_CanBeSet()
        {
            _controller.FadeDuration = 2.0f;
            Assert.AreEqual(2.0f, _controller.FadeDuration, 0.01f);
        }

        [Test]
        public void FadeDuration_MinimumClamped()
        {
            _controller.FadeDuration = 0.01f;
            Assert.AreEqual(0.1f, _controller.FadeDuration, 0.01f);
        }

        // ----------------------------------------------------------------
        // TC-10: TransitionStateChangedEvent
        // ----------------------------------------------------------------

        [Test]
        public void BeginTransition_PublishesStateChangedEvent()
        {
            TransitionStateChangedEvent received = default;
            EventBus.Subscribe<TransitionStateChangedEvent>(e => received = e);

            _floorManager.Initialize(RunConfig.CreateStandard());
            _controller.BeginTransition();

            Assert.AreEqual(TransitionState.Idle, received.OldState);
            Assert.AreEqual(TransitionState.FadingOut, received.NewState);
        }

        // ----------------------------------------------------------------
        // TC-11: FadeRequestedEvent on fade in
        // ----------------------------------------------------------------

        [Test]
        public void Tick_FadeIn_PublishesFadeInEvent()
        {
            var events = new List<FadeRequestedEvent>();
            EventBus.Subscribe<FadeRequestedEvent>(e => events.Add(e));

            _floorManager.Initialize(RunConfig.CreateStandard());
            _controller.BeginTransition();

            events.Clear();
            _mockTime = 1.1f;
            _controller.Tick();

            Assert.IsTrue(events.Exists(e => e.IsFadeIn));
        }

        // ----------------------------------------------------------------
        // TC-12: TargetFloor
        // ----------------------------------------------------------------

        [Test]
        public void BeginTransition_SetsTargetFloor()
        {
            _floorManager.Initialize(RunConfig.CreateStandard());
            _controller.BeginTransition();

            Assert.AreEqual(1, _controller.TargetFloor);
        }

        // ----------------------------------------------------------------
        // TC-13: Reset
        // ----------------------------------------------------------------

        [Test]
        public void Reset_ClearsState()
        {
            _floorManager.Initialize(RunConfig.CreateStandard());
            _controller.BeginTransition();

            _controller.Reset();

            Assert.IsFalse(_controller.IsTransitioning);
            Assert.AreEqual(TransitionState.Idle, _controller.State);
        }

        // ----------------------------------------------------------------
        // TC-14: No lifecycle handler is fine
        // ----------------------------------------------------------------

        [Test]
        public void Tick_NoLifecycleHandler_DoesNotThrow()
        {
            _controller.SetStationLifecycle(null);
            _floorManager.Initialize(RunConfig.CreateStandard());
            _controller.BeginTransition();

            _mockTime = 1.1f;
            Assert.DoesNotThrow(() => _controller.Tick());
        }

        // ----------------------------------------------------------------
        // TC-15: Multiple transitions
        // ----------------------------------------------------------------

        [Test]
        public void MultipleTransitions_WorkSequentially()
        {
            var floors = new List<FloorConfig>
            {
                FloorConfig.CreateNormal(0),
                FloorConfig.CreateNormal(1),
                FloorConfig.CreateNormal(2)
            };
            _floorManager.Initialize(floors);

            // First transition
            _controller.BeginTransition();
            _mockTime = 1.1f;
            _controller.Tick();
            _mockTime = 2.2f;
            _controller.Tick();

            Assert.AreEqual(TransitionState.Complete, _controller.State);

            // Advance floor manager
            _floorManager.CompleteFloor();

            // Reset controller for next transition
            _controller.Reset();

            // Second transition
            Assert.IsTrue(_controller.BeginTransition());
            Assert.AreEqual(2, _controller.TargetFloor);
        }
    }
}
