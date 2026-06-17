// ============================================================================
// InputRemapperTests — 输入重映射测试
// ============================================================================

using NUnit.Framework;
using LastMetro.Player;

namespace LastMetro.Tests.EditMode
{
    [TestFixture]
    public sealed class InputRemapperTests
    {
        private InputRemapper _remapper;

        [SetUp]
        public void SetUp()
        {
            _remapper = new InputRemapper();
        }

        [Test]
        public void Defaults_HasAllActions()
        {
            Assert.IsTrue(_remapper.Bindings.ContainsKey(InputAction.MoveForward));
            Assert.IsTrue(_remapper.Bindings.ContainsKey(InputAction.Interact));
            Assert.IsTrue(_remapper.Bindings.ContainsKey(InputAction.Menu));
        }

        [Test]
        public void Defaults_MoveForwardIsW()
        {
            var binding = _remapper.GetBinding(InputAction.MoveForward);
            Assert.AreEqual(InputDevice.Keyboard, binding.Device);
            Assert.AreEqual(119, binding.KeyCode); // W
        }

        [Test]
        public void SetBinding_Succeeds()
        {
            var result = _remapper.SetBinding(InputAction.Interact, InputDevice.Keyboard, 102); // F
            Assert.AreEqual(RemapResult.Success, result);
        }

        [Test]
        public void SetBinding_FiresEvent()
        {
            InputAction? firedAction = null;
            _remapper.OnBindingChanged += (a, _, _) => firedAction = a;
            _remapper.SetBinding(InputAction.Interact, InputDevice.Keyboard, 102);
            Assert.AreEqual(InputAction.Interact, firedAction);
        }

        [Test]
        public void SetBinding_Conflict_ReturnsConflict()
        {
            // W is already MoveForward, try to bind Interact to W
            var result = _remapper.SetBinding(InputAction.Interact, InputDevice.Keyboard, 119);
            Assert.AreEqual(RemapResult.Conflict, result);
        }

        [Test]
        public void SetBinding_SameActionNoConflict()
        {
            // Rebinding same action to same key shouldn't conflict
            var result = _remapper.SetBinding(InputAction.MoveForward, InputDevice.Keyboard, 119);
            Assert.AreEqual(RemapResult.Success, result);
        }

        [Test]
        public void SetBinding_InvalidAction_ReturnsInvalid()
        {
            // InputAction enum value out of range — we can't easily test this
            // since all enum values are valid. Test with default value instead.
            var result = _remapper.SetBinding((InputAction)(-1), InputDevice.Keyboard, 200);
            Assert.AreEqual(RemapResult.InvalidAction, result);
        }

        [Test]
        public void SetBinding_ReservedKey_ReturnsReserved()
        {
            _remapper.AddReservedKey(999);
            var result = _remapper.SetBinding(InputAction.Interact, InputDevice.Keyboard, 999);
            Assert.AreEqual(RemapResult.ReservedKey, result);
        }

        [Test]
        public void ForceBinding_IgnoresConflict()
        {
            _remapper.ForceBinding(InputAction.Interact, InputDevice.Keyboard, 119); // W already used
            var binding = _remapper.GetBinding(InputAction.Interact);
            Assert.AreEqual(119, binding.KeyCode);
        }

        [Test]
        public void SwapBindings_ExchangesBindings()
        {
            var forwardBefore = _remapper.GetBinding(InputAction.MoveForward);
            var backwardBefore = _remapper.GetBinding(InputAction.MoveBackward);

            _remapper.SwapBindings(InputAction.MoveForward, InputAction.MoveBackward);

            var forwardAfter = _remapper.GetBinding(InputAction.MoveForward);
            var backwardAfter = _remapper.GetBinding(InputAction.MoveBackward);

            Assert.AreEqual(backwardBefore.KeyCode, forwardAfter.KeyCode);
            Assert.AreEqual(forwardBefore.KeyCode, backwardAfter.KeyCode);
        }

        [Test]
        public void ResetToDefaults_RestoresAll()
        {
            _remapper.SetBinding(InputAction.Interact, InputDevice.Keyboard, 102);
            _remapper.ResetToDefaults();
            var binding = _remapper.GetBinding(InputAction.Interact);
            Assert.AreEqual(101, binding.KeyCode); // E
        }

        [Test]
        public void ResetBinding_ResetsSingle()
        {
            _remapper.SetBinding(InputAction.Interact, InputDevice.Keyboard, 102);
            _remapper.ResetBinding(InputAction.Interact);
            var binding = _remapper.GetBinding(InputAction.Interact);
            Assert.AreEqual(101, binding.KeyCode); // E
        }

        [Test]
        public void FindConflict_ReturnsConflictingAction()
        {
            var conflict = new KeyBinding(InputAction.Interact, InputDevice.Keyboard, 119); // W
            var action = _remapper.FindConflict(conflict);
            Assert.AreEqual(InputAction.MoveForward, action);
        }

        [Test]
        public void FindConflict_NoConflict_ReturnsNull()
        {
            var noConflict = new KeyBinding(InputAction.Interact, InputDevice.Keyboard, 200);
            var action = _remapper.FindConflict(noConflict);
            Assert.IsNull(action);
        }

        [Test]
        public void AddPreset_CanLoad()
        {
            var preset = new InputPreset("TestPreset");
            preset.Bindings[InputAction.Interact] = new KeyBinding(InputAction.Interact, InputDevice.Keyboard, 113);
            _remapper.AddPreset(preset);

            Assert.IsTrue(_remapper.LoadPreset("TestPreset"));
            var binding = _remapper.GetBinding(InputAction.Interact);
            Assert.AreEqual(113, binding.KeyCode);
        }

        [Test]
        public void LoadPreset_FiresEvent()
        {
            var preset = new InputPreset("Test");
            preset.Bindings[InputAction.Interact] = new KeyBinding(InputAction.Interact, InputDevice.Keyboard, 113);
            _remapper.AddPreset(preset);

            InputPreset loaded = null;
            _remapper.OnPresetLoaded += p => loaded = p;
            _remapper.LoadPreset("Test");
            Assert.AreEqual("Test", loaded.Name);
        }

        [Test]
        public void LoadPreset_NonExisting_ReturnsFalse()
        {
            Assert.IsFalse(_remapper.LoadPreset("NonExistent"));
        }

        [Test]
        public void SaveAsPreset_SavesCurrentBindings()
        {
            _remapper.SetBinding(InputAction.Interact, InputDevice.Keyboard, 102);
            var preset = _remapper.SaveAsPreset("Saved");
            Assert.AreEqual("Saved", preset.Name);
            Assert.AreEqual(102, preset.Bindings[InputAction.Interact].KeyCode);
        }

        [Test]
        public void GetBinding_NonExisting_ReturnsDefault()
        {
            var binding = _remapper.GetBinding((InputAction)999);
            Assert.AreEqual(default(KeyBinding), binding);
        }

        [Test]
        public void PresetClone_Independent()
        {
            var original = new InputPreset("Orig");
            original.Bindings[InputAction.Interact] = new KeyBinding(InputAction.Interact, InputDevice.Keyboard, 113);
            var clone = original.Clone();
            clone.Name = "Clone";
            clone.Bindings[InputAction.Interact] = new KeyBinding(InputAction.Interact, InputDevice.Keyboard, 222);
            Assert.AreEqual(113, original.Bindings[InputAction.Interact].KeyCode);
        }

        [Test]
        public void DifferentDevice_SameKeyCode_NoConflict()
        {
            var result = _remapper.SetBinding(InputAction.Interact, InputDevice.Mouse, 119);
            Assert.AreEqual(RemapResult.Success, result);
        }
    }
}
