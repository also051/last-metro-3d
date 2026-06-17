// ============================================================================
// UIManager.cs — Last Metro UI System
// ============================================================================
// Stack-based UI state manager. Controls which screen is active, handles
// transitions (push/pop/switch), and publishes events for the view layer.
// Pure logic — no MonoBehaviour dependency.
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using LastMetro.Events;
using LastMetro.Foundation;

namespace LastMetro.UI
{
    /// <summary>
    /// Manages UI screen stack and state transitions.
    /// The view layer (MonoBehaviour) subscribes to events and renders.
    /// </summary>
    public class UIManager
    {
        private readonly Stack<UIState> _stack = new();
        private UIState _currentState = UIState.None;

        // Valid transitions: defines which states can be pushed from which
        private static readonly Dictionary<UIState, HashSet<UIState>> ValidTransitions = new()
        {
            { UIState.None, new HashSet<UIState> { UIState.MainMenu, UIState.Loading } },
            { UIState.MainMenu, new HashSet<UIState> { UIState.Lobby, UIState.Settings, UIState.Loading } },
            { UIState.Lobby, new HashSet<UIState> { UIState.MainMenu, UIState.Settings, UIState.Loading } },
            { UIState.InGame, new HashSet<UIState> { UIState.Pause, UIState.Inventory, UIState.Dialogue, UIState.Summary, UIState.Loading } },
            { UIState.Pause, new HashSet<UIState> { UIState.Settings, UIState.MainMenu } },
            { UIState.Settings, new HashSet<UIState> { /* popped back, not pushed forward */ } },
            { UIState.Inventory, new HashSet<UIState> { /* popped back */ } },
            { UIState.Dialogue, new HashSet<UIState> { /* popped back */ } },
            { UIState.Summary, new HashSet<UIState> { UIState.MainMenu, UIState.Loading } },
            { UIState.Loading, new HashSet<UIState> { UIState.InGame, UIState.MainMenu } }
        };

        // Default transition for each state change
        private static readonly Dictionary<UIState, UITransition> DefaultTransitions = new()
        {
            { UIState.MainMenu, UITransition.Fade },
            { UIState.Lobby, UITransition.SlideLeft },
            { UIState.InGame, UITransition.Fade },
            { UIState.Pause, UITransition.Pop },
            { UIState.Settings, UITransition.SlideLeft },
            { UIState.Inventory, UITransition.Pop },
            { UIState.Dialogue, UITransition.Pop },
            { UIState.Summary, UITransition.Fade },
            { UIState.Loading, UITransition.Fade }
        };

        public UIManager() { }

        // ----------------------------------------------------------------
        // State
        // ----------------------------------------------------------------

        /// <summary>Currently active (top of stack) UI state.</summary>
        public UIState CurrentState => _currentState;

        /// <summary>Full stack (top first). For debugging.</summary>
        public IReadOnlyCollection<UIState> Stack => _stack;

        /// <summary>Stack depth.</summary>
        public int StackDepth => _stack.Count;

        /// <summary>Is a specific screen currently on the stack?</summary>
        public bool IsOnStack(UIState state)
        {
            return _currentState == state || _stack.Contains(state);
        }

        // ----------------------------------------------------------------
        // Push — overlay a new screen on top
        // ----------------------------------------------------------------

        /// <summary>
        /// Pushes a new screen onto the stack. Current screen pauses.
        /// Returns true if transition was valid.
        /// </summary>
        public bool Push(UIState newState, UITransition? transition = null)
        {
            if (!CanTransitionTo(_currentState, newState))
                return false;

            var trans = transition ?? GetDefaultTransition(newState);
            var oldState = _currentState;

            // Push current onto stack (if not None)
            if (_currentState != UIState.None)
                _stack.Push(_currentState);

            _currentState = newState;

            EventBus.Publish(new UIStateChangedEvent(oldState, newState, trans, true));
            EventBus.Publish(new UIShowScreenEvent(newState));

            return true;
        }

        // ----------------------------------------------------------------
        // Pop — return to previous screen
        // ----------------------------------------------------------------

        /// <summary>
        /// Pops the current screen and returns to the previous one.
        /// Returns the popped state, or None if stack is empty.
        /// </summary>
        public UIState Pop(UITransition transition = UITransition.None)
        {
            if (_stack.Count == 0)
                return UIState.None;

            var oldState = _currentState;
            var newState = _stack.Pop();

            _currentState = newState;

            EventBus.Publish(new UIHideScreenEvent(oldState));
            EventBus.Publish(new UIStateChangedEvent(oldState, newState, transition, false));

            return newState;
        }

        // ----------------------------------------------------------------
        // Switch — replace current screen (no stack change)
        // ----------------------------------------------------------------

        /// <summary>
        /// Switches to a new screen without changing the stack depth.
        /// The current screen is replaced, not pushed.
        /// Returns true if transition was valid.
        /// </summary>
        public bool Switch(UIState newState, UITransition? transition = null)
        {
            if (!CanTransitionTo(_currentState, newState))
                return false;

            var trans = transition ?? GetDefaultTransition(newState);
            var oldState = _currentState;

            _currentState = newState;

            EventBus.Publish(new UIHideScreenEvent(oldState));
            EventBus.Publish(new UIStateChangedEvent(oldState, newState, trans, false));
            EventBus.Publish(new UIShowScreenEvent(newState));

            return true;
        }

        // ----------------------------------------------------------------
        // Clear — reset to a specific state
        // ----------------------------------------------------------------

        /// <summary>
        /// Clears the entire stack and sets a single state.
        /// Used for hard resets (e.g., returning to main menu).
        /// </summary>
        public void Clear(UIState newState)
        {
            // Hide all stacked screens
            while (_stack.Count > 0)
            {
                var stacked = _stack.Pop();
                EventBus.Publish(new UIHideScreenEvent(stacked));
            }

            if (_currentState != UIState.None)
                EventBus.Publish(new UIHideScreenEvent(_currentState));

            var oldState = _currentState;
            _currentState = newState;
            _stack.Clear();

            EventBus.Publish(new UIStateChangedEvent(oldState, newState, UITransition.Fade, false));

            if (newState != UIState.None)
                EventBus.Publish(new UIShowScreenEvent(newState));
        }

        // ----------------------------------------------------------------
        // Convenience methods
        // ----------------------------------------------------------------

        /// <summary>Pushes Pause screen (from InGame).</summary>
        public bool PushPause() => Push(UIState.Pause);

        /// <summary>Pushes Settings screen.</summary>
        public bool PushSettings() => Push(UIState.Settings);

        /// <summary>Pushes Inventory screen (from InGame).</summary>
        public bool PushInventory() => Push(UIState.Inventory);

        /// <summary>Pushes Dialogue screen (from InGame).</summary>
        public bool PushDialogue() => Push(UIState.Dialogue);

        /// <summary>Pops back to InGame.</summary>
        public UIState PopToInGame()
        {
            while (_currentState != UIState.InGame && _stack.Count > 0)
                Pop();
            return _currentState;
        }

        /// <summary>Pops back to MainMenu.</summary>
        public UIState PopToMainMenu()
        {
            while (_currentState != UIState.MainMenu && _stack.Count > 0)
                Pop();
            return _currentState;
        }

        // ----------------------------------------------------------------
        // Validation
        // ----------------------------------------------------------------

        /// <summary>
        /// Validates the current stack. Returns issues.
        /// </summary>
        public List<string> Validate()
        {
            var issues = new List<string>();

            if (_currentState == UIState.None && _stack.Count > 0)
                issues.Add("状态为None但栈不为空");

            // Check for duplicates in stack (not allowed)
            var seen = new HashSet<UIState>();
            foreach (var state in _stack)
            {
                if (!seen.Add(state))
                    issues.Add($"栈中有重复状态: {state}");
            }

            return issues;
        }

        // ----------------------------------------------------------------
        // Internals
        // ----------------------------------------------------------------

        private static bool CanTransitionTo(UIState from, UIState to)
        {
            if (from == to) return false;
            if (!ValidTransitions.TryGetValue(from, out var valid))
                return false;
            return valid.Contains(to);
        }

        private static UITransition GetDefaultTransition(UIState state)
        {
            return DefaultTransitions.TryGetValue(state, out var trans) ? trans : UITransition.None;
        }
    }
}
