// ============================================================================
// UIManagerTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for UIManager stack-based state machine.
// Run via Unity Test Runner (EditMode).
// ============================================================================

using NUnit.Framework;
using LastMetro.UI;
using LastMetro.Events;
using LastMetro.Foundation;

namespace LastMetro.Tests
{
    [TestFixture]
    public class UIManagerTests
    {
        private UIManager _ui;

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
            _ui = new UIManager();
        }

        // ----------------------------------------------------------------
        // TC-01: Initial state is None
        // ----------------------------------------------------------------

        [Test]
        public void InitialState_IsNone()
        {
            Assert.AreEqual(UIState.None, _ui.CurrentState);
            Assert.AreEqual(0, _ui.StackDepth);
        }

        // ----------------------------------------------------------------
        // TC-02: Push transitions to new state
        // ----------------------------------------------------------------

        [Test]
        public void Push_TransitionsToNewState()
        {
            Assert.IsTrue(_ui.Push(UIState.MainMenu));
            Assert.AreEqual(UIState.MainMenu, _ui.CurrentState);
        }

        // ----------------------------------------------------------------
        // TC-03: Push publishes events
        // ----------------------------------------------------------------

        [Test]
        public void Push_PublishesEvents()
        {
            UIStateChangedEvent stateEvt = default;
            UIShowScreenEvent showEvt = default;
            EventBus.Subscribe<UIStateChangedEvent>(evt => stateEvt = evt);
            EventBus.Subscribe<UIShowScreenEvent>(evt => showEvt = evt);

            _ui.Push(UIState.MainMenu);

            Assert.AreEqual(UIState.None, stateEvt.OldState);
            Assert.AreEqual(UIState.MainMenu, stateEvt.NewState);
            Assert.IsTrue(stateEvt.IsStackPush);
            Assert.AreEqual(UIState.MainMenu, showEvt.Screen);
        }

        // ----------------------------------------------------------------
        // TC-04: Push invalid transition returns false
        // ----------------------------------------------------------------

        [Test]
        public void Push_InvalidTransition_ReturnsFalse()
        {
            _ui.Push(UIState.MainMenu);
            Assert.IsFalse(_ui.Push(UIState.InGame)); // MainMenu can't go to InGame directly
        }

        // ----------------------------------------------------------------
        // TC-05: Push same state returns false
        // ----------------------------------------------------------------

        [Test]
        public void Push_SameState_ReturnsFalse()
        {
            _ui.Push(UIState.MainMenu);
            Assert.IsFalse(_ui.Push(UIState.MainMenu));
        }

        // ----------------------------------------------------------------
        // TC-06: Pop returns to previous state
        // ----------------------------------------------------------------

        [Test]
        public void Pop_ReturnsToPreviousState()
        {
            _ui.Push(UIState.MainMenu);
            _ui.Push(UIState.Settings);

            Assert.AreEqual(UIState.Settings, _ui.CurrentState);

            _ui.Pop();
            Assert.AreEqual(UIState.MainMenu, _ui.CurrentState);
        }

        // ----------------------------------------------------------------
        // TC-07: Pop on empty stack returns None
        // ----------------------------------------------------------------

        [Test]
        public void Pop_EmptyStack_ReturnsNone()
        {
            var result = _ui.Pop();
            Assert.AreEqual(UIState.None, result);
        }

        // ----------------------------------------------------------------
        // TC-08: Pop publishes hide event
        // ----------------------------------------------------------------

        [Test]
        public void Pop_PublishesHideEvent()
        {
            UIHideScreenEvent hideEvt = default;
            EventBus.Subscribe<UIHideScreenEvent>(evt => hideEvt = evt);

            _ui.Push(UIState.MainMenu);
            _ui.Push(UIState.Settings);
            _ui.Pop();

            Assert.AreEqual(UIState.Settings, hideEvt.Screen);
        }

        // ----------------------------------------------------------------
        // TC-09: Switch replaces current state
        // ----------------------------------------------------------------

        [Test]
        public void Switch_ReplacesCurrentState()
        {
            _ui.Push(UIState.MainMenu);
            _ui.Push(UIState.Settings);
            _ui.Pop(); // back to MainMenu

            Assert.IsTrue(_ui.Switch(UIState.Lobby));
            Assert.AreEqual(UIState.Lobby, _ui.CurrentState);
            Assert.AreEqual(0, _ui.StackDepth); // no stack change
        }

        // ----------------------------------------------------------------
        // TC-10: Switch publishes hide + state change + show events
        // ----------------------------------------------------------------

        [Test]
        public void Switch_PublishesAllEvents()
        {
            int eventCount = 0;
            EventBus.Subscribe<UIHideScreenEvent>(_ => eventCount++);
            EventBus.Subscribe<UIStateChangedEvent>(_ => eventCount++);
            EventBus.Subscribe<UIShowScreenEvent>(_ => eventCount++);

            _ui.Push(UIState.MainMenu);
            eventCount = 0;

            _ui.Switch(UIState.Lobby);

            Assert.AreEqual(3, eventCount); // hide + state changed + show
        }

        // ----------------------------------------------------------------
        // TC-11: Clear resets stack
        // ----------------------------------------------------------------

        [Test]
        public void Clear_ResetsStack()
        {
            _ui.Push(UIState.MainMenu);
            _ui.Push(UIState.Settings);

            _ui.Clear(UIState.MainMenu);

            Assert.AreEqual(UIState.MainMenu, _ui.CurrentState);
            Assert.AreEqual(0, _ui.StackDepth);
        }

        // ----------------------------------------------------------------
        // TC-12: Clear publishes hide for all stacked screens
        // ----------------------------------------------------------------

        [Test]
        public void Clear_HidesAllStackedScreens()
        {
            int hideCount = 0;
            EventBus.Subscribe<UIHideScreenEvent>(_ => hideCount++);

            _ui.Push(UIState.MainMenu);
            _ui.Push(UIState.Settings);

            _ui.Clear(UIState.MainMenu);

            Assert.GreaterOrEqual(hideCount, 2); // Settings + MainMenu
        }

        // ----------------------------------------------------------------
        // TC-13: PushPause convenience
        // ----------------------------------------------------------------

        [Test]
        public void PushPause_Works()
        {
            _ui.Push(UIState.MainMenu);
            _ui.Switch(UIState.Loading);
            _ui.Switch(UIState.InGame);

            Assert.IsTrue(_ui.PushPause());
            Assert.AreEqual(UIState.Pause, _ui.CurrentState);
        }

        // ----------------------------------------------------------------
        // TC-14: PushSettings from various states
        // ----------------------------------------------------------------

        [Test]
        public void PushSettings_FromMainMenu_Works()
        {
            _ui.Push(UIState.MainMenu);
            Assert.IsTrue(_ui.PushSettings());
            Assert.AreEqual(UIState.Settings, _ui.CurrentState);
        }

        [Test]
        public void PushSettings_FromPause_Works()
        {
            _ui.Push(UIState.MainMenu);
            _ui.Switch(UIState.Loading);
            _ui.Switch(UIState.InGame);
            _ui.PushPause();

            Assert.IsTrue(_ui.PushSettings());
            Assert.AreEqual(UIState.Settings, _ui.CurrentState);
        }

        // ----------------------------------------------------------------
        // TC-15: PopToInGame
        // ----------------------------------------------------------------

        [Test]
        public void PopToInGame_ReturnsToInGame()
        {
            _ui.Push(UIState.MainMenu);
            _ui.Switch(UIState.Loading);
            _ui.Switch(UIState.InGame);
            _ui.PushPause();
            _ui.PushSettings();

            _ui.PopToInGame();

            Assert.AreEqual(UIState.InGame, _ui.CurrentState);
        }

        // ----------------------------------------------------------------
        // TC-16: PopToMainMenu
        // ----------------------------------------------------------------

        [Test]
        public void PopToMainMenu_ReturnsToMainMenu()
        {
            _ui.Push(UIState.MainMenu);
            _ui.PushSettings();

            _ui.PopToMainMenu();

            Assert.AreEqual(UIState.MainMenu, _ui.CurrentState);
        }

        // ----------------------------------------------------------------
        // TC-17: IsOnStack
        // ----------------------------------------------------------------

        [Test]
        public void IsOnStack_Correct()
        {
            _ui.Push(UIState.MainMenu);
            _ui.Push(UIState.Settings);

            Assert.IsTrue(_ui.IsOnStack(UIState.MainMenu));
            Assert.IsTrue(_ui.IsOnStack(UIState.Settings));
            Assert.IsFalse(_ui.IsOnStack(UIState.InGame));
        }

        // ----------------------------------------------------------------
        // TC-18: Validate — valid state
        // ----------------------------------------------------------------

        [Test]
        public void Validate_ValidState_NoIssues()
        {
            _ui.Push(UIState.MainMenu);
            var issues = _ui.Validate();
            Assert.AreEqual(0, issues.Count);
        }

        // ----------------------------------------------------------------
        // TC-19: UIState enum values
        // ----------------------------------------------------------------

        [Test]
        public void UIState_HasExpectedValues()
        {
            Assert.AreEqual(10, System.Enum.GetValues(typeof(UIState)).Length);
        }

        // ----------------------------------------------------------------
        // TC-20: UITransition enum values
        // ----------------------------------------------------------------

        [Test]
        public void UITransition_HasExpectedValues()
        {
            Assert.AreEqual(5, System.Enum.GetValues(typeof(UITransition)).Length);
        }

        // ----------------------------------------------------------------
        // TC-21: Full navigation flow
        // ----------------------------------------------------------------

        [Test]
        public void FullFlow_MainMenuToInGameAndBack()
        {
            _ui.Push(UIState.MainMenu);
            Assert.AreEqual(UIState.MainMenu, _ui.CurrentState);

            _ui.Switch(UIState.Lobby);
            Assert.AreEqual(UIState.Lobby, _ui.CurrentState);

            _ui.Switch(UIState.Loading);
            Assert.AreEqual(UIState.Loading, _ui.CurrentState);

            _ui.Switch(UIState.InGame);
            Assert.AreEqual(UIState.InGame, _ui.CurrentState);

            _ui.PushPause();
            Assert.AreEqual(UIState.Pause, _ui.CurrentState);

            _ui.Pop();
            Assert.AreEqual(UIState.InGame, _ui.CurrentState);

            _ui.Clear(UIState.MainMenu);
            Assert.AreEqual(UIState.MainMenu, _ui.CurrentState);
            Assert.AreEqual(0, _ui.StackDepth);
        }
    }
}
