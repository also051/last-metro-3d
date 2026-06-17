// ============================================================================
// PuzzleBase.cs — Last Metro Station System
// ============================================================================
// Abstract base class for puzzles. Puzzles are interactive challenges that
// players must solve to progress. Concrete implementations define specific
// puzzle mechanics (code lock, item collection, sequence, etc.).
// ============================================================================

using System.Collections.Generic;
using LastMetro.Events;
using LastMetro.Foundation;
using UnityEngine;

namespace LastMetro.Station
{
    /// <summary>
    /// Current state of a puzzle.
    /// </summary>
    public enum PuzzleState
    {
        Inactive,   // 未激活 — not yet available
        Available,  // 可用 — player can interact
        InProgress, // 进行中 — player is working on it
        Solved,     // 已解决 — completed successfully
        Failed      // 已失败 — failed / locked out
    }

    /// <summary>
    /// Type of puzzle for categorization.
    /// </summary>
    public enum PuzzleType
    {
        CodeLock,       // 密码锁 — enter correct code
        ItemCollection, // 物品收集 — find and place items
        Sequence,       // 顺序谜题 — perform actions in order
        Environmental   // 环境谜题 — interact with environment
    }

    /// <summary>
    /// Event published when puzzle state changes.
    /// </summary>
    public readonly struct PuzzleStateChangedEvent
    {
        public readonly int PuzzleId;
        public readonly PuzzleType Type;
        public readonly PuzzleState OldState;
        public readonly PuzzleState NewState;
        public readonly int RoomId;

        public PuzzleStateChangedEvent(int puzzleId, PuzzleType type,
            PuzzleState oldState, PuzzleState newState, int roomId)
        {
            PuzzleId = puzzleId;
            Type = type;
            OldState = oldState;
            NewState = newState;
            RoomId = roomId;
        }
    }

    /// <summary>
    /// Event published when a player makes progress on a puzzle.
    /// </summary>
    public readonly struct PuzzleProgressEvent
    {
        public readonly int PuzzleId;
        public readonly int PlayerActorId;
        public readonly float Progress; // 0.0 to 1.0

        public PuzzleProgressEvent(int puzzleId, int playerActorId, float progress)
        {
            PuzzleId = puzzleId;
            PlayerActorId = playerActorId;
            Progress = progress;
        }
    }

    /// <summary>
    /// Abstract base class for all puzzles.
    /// Subclasses implement specific puzzle logic.
    /// </summary>
    public abstract class PuzzleBase
    {
        /// <summary>Unique puzzle ID.</summary>
        public int PuzzleId { get; }

        /// <summary>Puzzle type.</summary>
        public abstract PuzzleType Type { get; }

        /// <summary>Room this puzzle is in.</summary>
        public int RoomId { get; }

        /// <summary>Current state.</summary>
        public PuzzleState State { get; private set; }

        /// <summary>Completion progress (0.0 to 1.0).</summary>
        public float Progress { get; private set; }

        protected PuzzleBase(int puzzleId, int roomId)
        {
            PuzzleId = puzzleId;
            RoomId = roomId;
            State = PuzzleState.Inactive;
            Progress = 0f;
        }

        // ----------------------------------------------------------------
        // State management
        // ----------------------------------------------------------------

        /// <summary>
        /// Transitions to a new state. Returns true if valid transition.
        /// </summary>
        protected bool TransitionTo(PuzzleState newState)
        {
            if (!IsValidTransition(State, newState))
                return false;

            var oldState = State;
            State = newState;

            EventBus.Publish(new PuzzleStateChangedEvent(
                PuzzleId, Type, oldState, newState, RoomId));

            return true;
        }

        /// <summary>
        /// Activates the puzzle (Inactive → Available).
        /// </summary>
        public bool Activate()
        {
            return TransitionTo(PuzzleState.Available);
        }

        /// <summary>
        /// Player starts interacting (Available → InProgress).
        /// </summary>
        public bool StartInteraction(int playerActorId)
        {
            if (State == PuzzleState.Available)
            {
                return TransitionTo(PuzzleState.InProgress);
            }
            return false;
        }

        /// <summary>
        /// Reports progress. Subclasses call this when player makes progress.
        /// </summary>
        protected void ReportProgress(int playerActorId, float progress)
        {
            Progress = Mathf.Clamp01(progress);
            EventBus.Publish(new PuzzleProgressEvent(PuzzleId, playerActorId, Progress));
        }

        /// <summary>
        /// Solves the puzzle (InProgress/Available → Solved).
        /// </summary>
        public bool Solve(int playerActorId)
        {
            if (State != PuzzleState.InProgress && State != PuzzleState.Available)
                return false;

            Progress = 1f;
            return TransitionTo(PuzzleState.Solved);
        }

        /// <summary>
        /// Fails the puzzle (InProgress → Failed).
        /// </summary>
        public bool Fail()
        {
            if (State != PuzzleState.InProgress)
                return false;

            return TransitionTo(PuzzleState.Failed);
        }

        /// <summary>
        /// Resets the puzzle back to Available (from Failed).
        /// </summary>
        public bool Reset()
        {
            if (State != PuzzleState.Failed)
                return false;

            Progress = 0f;
            return TransitionTo(PuzzleState.Available);
        }

        // ----------------------------------------------------------------
        // Abstract: subclass implements specific logic
        // ----------------------------------------------------------------

        /// <summary>
        /// Attempt to solve with a specific input. Returns true if solved.
        /// Subclasses define what "input" means (code, item ID, action, etc.).
        /// </summary>
        public abstract bool TrySolve(int playerActorId, string input);

        // ----------------------------------------------------------------
        // Helpers
        // ----------------------------------------------------------------

        public bool IsSolved => State == PuzzleState.Solved;
        public bool IsAvailable => State == PuzzleState.Available;
        public bool IsInProgress => State == PuzzleState.InProgress;

        private static bool IsValidTransition(PuzzleState from, PuzzleState to)
        {
            return from switch
            {
                PuzzleState.Inactive => to == PuzzleState.Available,
                PuzzleState.Available => to == PuzzleState.InProgress || to == PuzzleState.Solved,
                PuzzleState.InProgress => to == PuzzleState.Solved || to == PuzzleState.Failed,
                PuzzleState.Failed => to == PuzzleState.Available,
                _ => false // Solved is terminal
            };
        }
    }

    // ====================================================================
    // Concrete implementation: Code Lock Puzzle
    // ====================================================================

    /// <summary>
    /// Player must enter a numeric code to solve.
    /// </summary>
    public class CodeLockPuzzle : PuzzleBase
    {
        public override PuzzleType Type => PuzzleType.CodeLock;

        private readonly string _correctCode;
        private int _attempts;
        private readonly int _maxAttempts;

        public CodeLockPuzzle(int puzzleId, int roomId, string correctCode, int maxAttempts = 3)
            : base(puzzleId, roomId)
        {
            _correctCode = correctCode;
            _maxAttempts = maxAttempts;
            _attempts = 0;
        }

        public int AttemptsRemaining => _maxAttempts - _attempts;

        public override bool TrySolve(int playerActorId, string input)
        {
            if (State != PuzzleState.Available && State != PuzzleState.InProgress)
                return false;

            if (State == PuzzleState.Available)
                StartInteraction(playerActorId);

            _attempts++;

            if (input == _correctCode)
            {
                Solve(playerActorId);
                return true;
            }

            ReportProgress(playerActorId, 0f);

            if (_attempts >= _maxAttempts)
            {
                Fail();
            }

            return false;
        }
    }

    // ====================================================================
    // Concrete implementation: Item Collection Puzzle
    // ====================================================================

    /// <summary>
    /// Player must collect and place required items.
    /// </summary>
    public class ItemCollectionPuzzle : PuzzleBase
    {
        public override PuzzleType Type => PuzzleType.ItemCollection;

        private readonly HashSet<string> _requiredItems;
        private readonly HashSet<string> _collectedItems = new();

        public ItemCollectionPuzzle(int puzzleId, int roomId, IEnumerable<string> requiredItems)
            : base(puzzleId, roomId)
        {
            _requiredItems = new HashSet<string>(requiredItems);
        }

        public int RequiredCount => _requiredItems.Count;
        public int CollectedCount => _collectedItems.Count;

        /// <summary>
        /// Player submits an item. Returns true if puzzle is now solved.
        /// </summary>
        public bool SubmitItem(int playerActorId, string itemId)
        {
            if (State != PuzzleState.Available && State != PuzzleState.InProgress)
                return false;

            if (State == PuzzleState.Available)
                StartInteraction(playerActorId);

            if (!_requiredItems.Contains(itemId))
                return false;

            _collectedItems.Add(itemId);

            float progress = (float)_collectedItems.Count / _requiredItems.Count;
            ReportProgress(playerActorId, progress);

            if (_collectedItems.Count >= _requiredItems.Count)
            {
                Solve(playerActorId);
                return true;
            }

            return false;
        }

        public override bool TrySolve(int playerActorId, string input)
        {
            return SubmitItem(playerActorId, input);
        }
    }

    // ====================================================================
    // Concrete implementation: Sequence Puzzle
    // ====================================================================

    /// <summary>
    /// Player must perform actions in the correct order.
    /// Each step is a string identifier. Wrong order resets progress.
    /// </summary>
    public class SequencePuzzle : PuzzleBase
    {
        public override PuzzleType Type => PuzzleType.Sequence;

        private readonly List<string> _correctSequence;
        private int _currentStep;
        private readonly bool _resetOnWrong;

        /// <summary>Number of steps in the sequence.</summary>
        public int StepCount => _correctSequence.Count;

        /// <summary>Current step index (0-based).</summary>
        public int CurrentStep => _currentStep;

        /// <summary>The expected next step ID.</summary>
        public string ExpectedNextStep =>
            _currentStep < _correctSequence.Count ? _correctSequence[_currentStep] : null;

        /// <summary>
        /// Creates a sequence puzzle.
        /// </summary>
        /// <param name="puzzleId">Unique puzzle ID.</param>
        /// <param name="roomId">Room containing the puzzle.</param>
        /// <param name="correctSequence">Ordered list of step IDs.</param>
        /// <param name="resetOnWrong">If true, wrong step resets all progress.</param>
        public SequencePuzzle(int puzzleId, int roomId, IEnumerable<string> correctSequence,
            bool resetOnWrong = true)
            : base(puzzleId, roomId)
        {
            _correctSequence = new List<string>(correctSequence);
            _resetOnWrong = resetOnWrong;
            _currentStep = 0;
        }

        /// <summary>
        /// Player performs a step. Returns true if puzzle is now solved.
        /// </summary>
        public bool PerformStep(int playerActorId, string stepId)
        {
            if (State != PuzzleState.Available && State != PuzzleState.InProgress)
                return false;

            if (State == PuzzleState.Available)
                StartInteraction(playerActorId);

            if (stepId == _correctSequence[_currentStep])
            {
                _currentStep++;
                float progress = (float)_currentStep / _correctSequence.Count;
                ReportProgress(playerActorId, progress);

                if (_currentStep >= _correctSequence.Count)
                {
                    Solve(playerActorId);
                    return true;
                }
            }
            else if (_resetOnWrong)
            {
                _currentStep = 0;
                ReportProgress(playerActorId, 0f);
            }

            return false;
        }

        public override bool TrySolve(int playerActorId, string input)
        {
            return PerformStep(playerActorId, input);
        }
    }

    // ====================================================================
    // Concrete implementation: Environmental Puzzle
    // ====================================================================

    /// <summary>
    /// Player must interact with environment objects in a specific way.
    /// Consists of multiple "targets" that must be activated.
    /// Unlike SequencePuzzle, order doesn't matter — all targets must be hit.
    /// </summary>
    public class EnvironmentalPuzzle : PuzzleBase
    {
        public override PuzzleType Type => PuzzleType.Environmental;

        private readonly HashSet<string> _requiredTargets;
        private readonly HashSet<string> _activatedTargets = new();
        private readonly Dictionary<string, string> _targetHints;

        /// <summary>Number of targets to activate.</summary>
        public int TargetCount => _requiredTargets.Count;

        /// <summary>Number of targets activated so far.</summary>
        public int ActivatedCount => _activatedTargets.Count;

        /// <summary>All target IDs.</summary>
        public IEnumerable<string> RequiredTargets => _requiredTargets;

        /// <summary>Activated target IDs.</summary>
        public IEnumerable<string> ActivatedTargets => _activatedTargets;

        /// <summary>
        /// Creates an environmental puzzle.
        /// </summary>
        /// <param name="puzzleId">Unique puzzle ID.</param>
        /// <param name="roomId">Room containing the puzzle.</param>
        /// <param name="requiredTargets">Set of target IDs that must be activated.</param>
        /// <param name="hints">Optional hints for each target (targetId → hint text).</param>
        public EnvironmentalPuzzle(int puzzleId, int roomId, IEnumerable<string> requiredTargets,
            Dictionary<string, string> hints = null)
            : base(puzzleId, roomId)
        {
            _requiredTargets = new HashSet<string>(requiredTargets);
            _targetHints = hints ?? new Dictionary<string, string>();
        }

        /// <summary>
        /// Gets the hint for a target, or null if no hint.
        /// </summary>
        public string GetHint(string targetId)
        {
            _targetHints.TryGetValue(targetId, out var hint);
            return hint;
        }

        /// <summary>
        /// Checks if a target has been activated.
        /// </summary>
        public bool IsTargetActivated(string targetId)
        {
            return _activatedTargets.Contains(targetId);
        }

        /// <summary>
        /// Player activates an environment target. Returns true if puzzle is now solved.
        /// </summary>
        public bool ActivateTarget(int playerActorId, string targetId)
        {
            if (State != PuzzleState.Available && State != PuzzleState.InProgress)
                return false;

            if (State == PuzzleState.Available)
                StartInteraction(playerActorId);

            if (!_requiredTargets.Contains(targetId))
                return false;

            if (_activatedTargets.Contains(targetId))
                return false; // Already activated

            _activatedTargets.Add(targetId);

            float progress = (float)_activatedTargets.Count / _requiredTargets.Count;
            ReportProgress(playerActorId, progress);

            if (_activatedTargets.Count >= _requiredTargets.Count)
            {
                Solve(playerActorId);
                return true;
            }

            return false;
        }

        public override bool TrySolve(int playerActorId, string input)
        {
            return ActivateTarget(playerActorId, input);
        }
    }
}
