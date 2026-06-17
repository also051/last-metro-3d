// ============================================================================
// InteractionManagerTests — 交互管理器测试
// ============================================================================

using NUnit.Framework;
using LastMetro.Interaction;
using LastMetro.Player;

namespace LastMetro.Tests.EditMode
{
    [TestFixture]
    public sealed class InteractionManagerTests
    {
        private InteractionManager _manager;

        [SetUp]
        public void SetUp()
        {
            _manager = new InteractionManager();
        }

        // ----------------------------------------------------------------
        // TC-01: Register adds to count
        // ----------------------------------------------------------------

        [Test]
        public void Register_IncreasesCount()
        {
            var interactable = new TestInteractable();
            _manager.Register(interactable);
            Assert.AreEqual(1, _manager.RegisteredCount);
        }

        // ----------------------------------------------------------------
        // TC-02: Unregister removes
        // ----------------------------------------------------------------

        [Test]
        public void Unregister_DecreasesCount()
        {
            var interactable = new TestInteractable();
            _manager.Register(interactable);
            _manager.Unregister(interactable);
            Assert.AreEqual(0, _manager.RegisteredCount);
        }

        // ----------------------------------------------------------------
        // TC-03: Register null does nothing
        // ----------------------------------------------------------------

        [Test]
        public void Register_Null_NoError()
        {
            _manager.Register(null);
            Assert.AreEqual(0, _manager.RegisteredCount);
        }

        // ----------------------------------------------------------------
        // TC-04: Unregister non-existing does nothing
        // ----------------------------------------------------------------

        [Test]
        public void Unregister_NonExisting_NoError()
        {
            var interactable = new TestInteractable();
            _manager.Unregister(interactable);
            Assert.AreEqual(0, _manager.RegisteredCount);
        }

        // ----------------------------------------------------------------
        // TC-05: SetTarget sets current target
        // ----------------------------------------------------------------

        [Test]
        public void SetTarget_SetsCurrentTarget()
        {
            var interactable = new TestInteractable();
            _manager.SetTarget(interactable);

            Assert.AreEqual(interactable, _manager.CurrentTarget);
            Assert.IsTrue(_manager.HasTarget);
        }

        // ----------------------------------------------------------------
        // TC-06: TryInteract with target succeeds
        // ----------------------------------------------------------------

        [Test]
        public void TryInteract_WithTarget_Succeeds()
        {
            var interactable = new TestInteractable();
            _manager.SetTarget(interactable);

            bool result = _manager.TryInteract(0);

            Assert.IsTrue(result);
            Assert.IsTrue(interactable.WasInteracted);
        }

        // ----------------------------------------------------------------
        // TC-07: TryInteract without target fails
        // ----------------------------------------------------------------

        [Test]
        public void TryInteract_NoTarget_ReturnsFalse()
        {
            bool result = _manager.TryInteract(0);
            Assert.IsFalse(result);
        }

        // ----------------------------------------------------------------
        // TC-08: TryInteract disabled target fails
        // ----------------------------------------------------------------

        [Test]
        public void TryInteract_Disabled_ReturnsFalse()
        {
            var interactable = new TestInteractable();
            interactable.SetEnabled(false);
            _manager.SetTarget(interactable);

            bool result = _manager.TryInteract(0);

            Assert.IsFalse(result);
            Assert.IsFalse(interactable.WasInteracted);
        }

        // ----------------------------------------------------------------
        // TC-09: Unregister current target clears it
        // ----------------------------------------------------------------

        [Test]
        public void Unregister_CurrentTarget_ClearsTarget()
        {
            var interactable = new TestInteractable();
            _manager.Register(interactable);
            _manager.SetTarget(interactable);

            _manager.Unregister(interactable);

            Assert.IsNull(_manager.CurrentTarget);
            Assert.IsFalse(_manager.HasTarget);
        }

        // ----------------------------------------------------------------
        // TC-10: Default state has no target
        // ----------------------------------------------------------------

        [Test]
        public void DefaultState_NoTarget()
        {
            Assert.IsNull(_manager.CurrentTarget);
            Assert.IsFalse(_manager.HasTarget);
            Assert.AreEqual(0, _manager.RegisteredCount);
        }

        // ----------------------------------------------------------------
        // TC-11: Register duplicate does not increase count
        // ----------------------------------------------------------------

        [Test]
        public void Register_Duplicate_DoesNotIncreaseCount()
        {
            var interactable = new TestInteractable();
            _manager.Register(interactable);
            _manager.Register(interactable);
            Assert.AreEqual(1, _manager.RegisteredCount);
        }

        // ----------------------------------------------------------------
        // TC-12: TryInteract calls OnInteract exactly once
        // ----------------------------------------------------------------

        [Test]
        public void TryInteract_CallsOnInteractOnce()
        {
            var interactable = new TestInteractable();
            _manager.SetTarget(interactable);

            _manager.TryInteract(0);
            _manager.TryInteract(0);

            Assert.AreEqual(2, interactable.InteractCount);
        }

        // ----------------------------------------------------------------
        // Helper: TestInteractable
        // ----------------------------------------------------------------

        private class TestInteractable : InteractableBase
        {
            public bool WasInteracted { get; private set; }
            public int InteractCount { get; private set; }

            public override string InteractionPrompt => "测试交互";

            public override void OnInteract()
            {
                WasInteracted = true;
                InteractCount++;
            }
        }
    }
}
