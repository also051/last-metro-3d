// ============================================================================
// PuzzleBaseTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for PuzzleBase abstract class and concrete implementations.
// Run via Unity Test Runner (EditMode).
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using LastMetro.Station;
using LastMetro.Events;
using LastMetro.Foundation;

namespace LastMetro.Tests
{
    [TestFixture]
    public class PuzzleBaseTests
    {
        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
        }

        // ----------------------------------------------------------------
        // TC-01: Initial state is Inactive
        // ----------------------------------------------------------------

        [Test]
        public void InitialState_IsInactive()
        {
            var puzzle = new CodeLockPuzzle(0, 1, "1234");
            Assert.AreEqual(PuzzleState.Inactive, puzzle.State);
        }

        // ----------------------------------------------------------------
        // TC-02: Activate transitions Inactive → Available
        // ----------------------------------------------------------------

        [Test]
        public void Activate_TransitionsToAvailable()
        {
            var puzzle = new CodeLockPuzzle(0, 1, "1234");
            Assert.IsTrue(puzzle.Activate());
            Assert.AreEqual(PuzzleState.Available, puzzle.State);
        }

        // ----------------------------------------------------------------
        // TC-03: Cannot activate twice
        // ----------------------------------------------------------------

        [Test]
        public void Activate_Twice_Fails()
        {
            var puzzle = new CodeLockPuzzle(0, 1, "1234");
            puzzle.Activate();
            Assert.IsFalse(puzzle.Activate());
        }

        // ----------------------------------------------------------------
        // TC-04: Activate publishes event
        // ----------------------------------------------------------------

        [Test]
        public void Activate_PublishesEvent()
        {
            PuzzleStateChangedEvent received = default;
            EventBus.Subscribe<PuzzleStateChangedEvent>(evt => received = evt);

            var puzzle = new CodeLockPuzzle(0, 1, "1234");
            puzzle.Activate();

            Assert.AreEqual(0, received.PuzzleId);
            Assert.AreEqual(PuzzleType.CodeLock, received.Type);
            Assert.AreEqual(PuzzleState.Inactive, received.OldState);
            Assert.AreEqual(PuzzleState.Available, received.NewState);
            Assert.AreEqual(1, received.RoomId);
        }

        // ----------------------------------------------------------------
        // TC-05: StartInteraction transitions Available → InProgress
        // ----------------------------------------------------------------

        [Test]
        public void StartInteraction_TransitionsToInProgress()
        {
            var puzzle = new CodeLockPuzzle(0, 1, "1234");
            puzzle.Activate();

            Assert.IsTrue(puzzle.StartInteraction(1));
            Assert.AreEqual(PuzzleState.InProgress, puzzle.State);
        }

        // ----------------------------------------------------------------
        // TC-06: Cannot start interaction from Inactive
        // ----------------------------------------------------------------

        [Test]
        public void StartInteraction_FromInactive_Fails()
        {
            var puzzle = new CodeLockPuzzle(0, 1, "1234");
            Assert.IsFalse(puzzle.StartInteraction(1));
        }

        // ----------------------------------------------------------------
        // TC-07: Solve from InProgress
        // ----------------------------------------------------------------

        [Test]
        public void Solve_FromInProgress_Succeeds()
        {
            var puzzle = new CodeLockPuzzle(0, 1, "1234");
            puzzle.Activate();
            puzzle.StartInteraction(1);

            Assert.IsTrue(puzzle.Solve(1));
            Assert.AreEqual(PuzzleState.Solved, puzzle.State);
            Assert.IsTrue(puzzle.IsSolved);
            Assert.AreEqual(1f, puzzle.Progress, 0.01f);
        }

        // ----------------------------------------------------------------
        // TC-08: Solve from Available (direct solve)
        // ----------------------------------------------------------------

        [Test]
        public void Solve_FromAvailable_Succeeds()
        {
            var puzzle = new CodeLockPuzzle(0, 1, "1234");
            puzzle.Activate();

            Assert.IsTrue(puzzle.Solve(1));
            Assert.AreEqual(PuzzleState.Solved, puzzle.State);
        }

        // ----------------------------------------------------------------
        // TC-09: Cannot solve from Inactive
        // ----------------------------------------------------------------

        [Test]
        public void Solve_FromInactive_Fails()
        {
            var puzzle = new CodeLockPuzzle(0, 1, "1234");
            Assert.IsFalse(puzzle.Solve(1));
        }

        // ----------------------------------------------------------------
        // TC-10: Cannot solve already solved
        // ----------------------------------------------------------------

        [Test]
        public void Solve_AlreadySolved_Fails()
        {
            var puzzle = new CodeLockPuzzle(0, 1, "1234");
            puzzle.Activate();
            puzzle.Solve(1);

            Assert.IsFalse(puzzle.Solve(1));
        }

        // ----------------------------------------------------------------
        // TC-11: Fail from InProgress
        // ----------------------------------------------------------------

        [Test]
        public void Fail_FromInProgress_Succeeds()
        {
            var puzzle = new CodeLockPuzzle(0, 1, "1234");
            puzzle.Activate();
            puzzle.StartInteraction(1);

            Assert.IsTrue(puzzle.Fail());
            Assert.AreEqual(PuzzleState.Failed, puzzle.State);
        }

        // ----------------------------------------------------------------
        // TC-12: Cannot fail from Available
        // ----------------------------------------------------------------

        [Test]
        public void Fail_FromAvailable_Fails()
        {
            var puzzle = new CodeLockPuzzle(0, 1, "1234");
            puzzle.Activate();

            Assert.IsFalse(puzzle.Fail());
        }

        // ----------------------------------------------------------------
        // TC-13: Reset from Failed → Available
        // ----------------------------------------------------------------

        [Test]
        public void Reset_FromFailed_Succeeds()
        {
            var puzzle = new CodeLockPuzzle(0, 1, "1234");
            puzzle.Activate();
            puzzle.StartInteraction(1);
            puzzle.Fail();

            Assert.IsTrue(puzzle.Reset());
            Assert.AreEqual(PuzzleState.Available, puzzle.State);
            Assert.AreEqual(0f, puzzle.Progress, 0.01f);
        }

        // ----------------------------------------------------------------
        // TC-14: Cannot reset from non-Failed
        // ----------------------------------------------------------------

        [Test]
        public void Reset_FromInProgress_Fails()
        {
            var puzzle = new CodeLockPuzzle(0, 1, "1234");
            puzzle.Activate();
            puzzle.StartInteraction(1);

            Assert.IsFalse(puzzle.Reset());
        }

        // ----------------------------------------------------------------
        // TC-15: Solve publishes event
        // ----------------------------------------------------------------

        [Test]
        public void Solve_PublishesEvent()
        {
            PuzzleStateChangedEvent received = default;
            EventBus.Subscribe<PuzzleStateChangedEvent>(evt => received = evt);

            var puzzle = new CodeLockPuzzle(0, 1, "1234");
            puzzle.Activate();
            puzzle.Solve(1);

            Assert.AreEqual(PuzzleState.Solved, received.NewState);
        }

        // ====================================================================
        // CodeLockPuzzle tests
        // ====================================================================

        // ----------------------------------------------------------------
        // TC-16: Correct code solves
        // ----------------------------------------------------------------

        [Test]
        public void CodeLock_CorrectCode_Solves()
        {
            var puzzle = new CodeLockPuzzle(0, 1, "5678");
            puzzle.Activate();

            Assert.IsTrue(puzzle.TrySolve(1, "5678"));
            Assert.IsTrue(puzzle.IsSolved);
        }

        // ----------------------------------------------------------------
        // TC-17: Wrong code doesn't solve
        // ----------------------------------------------------------------

        [Test]
        public void CodeLock_WrongCode_DoesNotSolve()
        {
            var puzzle = new CodeLockPuzzle(0, 1, "5678");
            puzzle.Activate();

            Assert.IsFalse(puzzle.TrySolve(1, "0000"));
            Assert.IsFalse(puzzle.IsSolved);
        }

        // ----------------------------------------------------------------
        // TC-18: Max attempts causes failure
        // ----------------------------------------------------------------

        [Test]
        public void CodeLock_MaxAttempts_Fails()
        {
            var puzzle = new CodeLockPuzzle(0, 1, "1234", maxAttempts: 2);
            puzzle.Activate();

            puzzle.TrySolve(1, "0000");
            Assert.AreEqual(PuzzleState.InProgress, puzzle.State);

            puzzle.TrySolve(1, "9999");
            Assert.AreEqual(PuzzleState.Failed, puzzle.State);
        }

        // ----------------------------------------------------------------
        // TC-19: Attempts remaining tracking
        // ----------------------------------------------------------------

        [Test]
        public void CodeLock_AttemptsRemaining_Tracked()
        {
            var puzzle = new CodeLockPuzzle(0, 1, "1234", maxAttempts: 3);
            puzzle.Activate();

            Assert.AreEqual(3, puzzle.AttemptsRemaining);
            puzzle.TrySolve(1, "0000");
            Assert.AreEqual(2, puzzle.AttemptsRemaining);
        }

        // ----------------------------------------------------------------
        // TC-20: Progress event published
        // ----------------------------------------------------------------

        [Test]
        public void CodeLock_PublishesProgressEvent()
        {
            PuzzleProgressEvent received = default;
            EventBus.Subscribe<PuzzleProgressEvent>(evt => received = evt);

            var puzzle = new CodeLockPuzzle(0, 1, "1234");
            puzzle.Activate();
            puzzle.TrySolve(1, "0000");

            Assert.AreEqual(0, received.PuzzleId);
            Assert.AreEqual(1, received.PlayerActorId);
        }

        // ====================================================================
        // ItemCollectionPuzzle tests
        // ====================================================================

        // ----------------------------------------------------------------
        // TC-21: SubmitItem collects items
        // ----------------------------------------------------------------

        [Test]
        public void ItemCollection_SubmitItem_Collects()
        {
            var puzzle = new ItemCollectionPuzzle(0, 1, new[] { "key_a", "key_b" });
            puzzle.Activate();

            Assert.IsFalse(puzzle.SubmitItem(1, "key_a"));
            Assert.AreEqual(1, puzzle.CollectedCount);
            Assert.IsFalse(puzzle.IsSolved);
        }

        // ----------------------------------------------------------------
        // TC-22: All items collected = solved
        // ----------------------------------------------------------------

        [Test]
        public void ItemCollection_AllItems_Solves()
        {
            var puzzle = new ItemCollectionPuzzle(0, 1, new[] { "key_a", "key_b" });
            puzzle.Activate();

            puzzle.SubmitItem(1, "key_a");
            Assert.IsTrue(puzzle.SubmitItem(1, "key_b"));
            Assert.IsTrue(puzzle.IsSolved);
        }

        // ----------------------------------------------------------------
        // TC-23: Wrong item ignored
        // ----------------------------------------------------------------

        [Test]
        public void ItemCollection_WrongItem_Ignored()
        {
            var puzzle = new ItemCollectionPuzzle(0, 1, new[] { "key_a" });
            puzzle.Activate();

            Assert.IsFalse(puzzle.SubmitItem(1, "wrong_item"));
            Assert.AreEqual(0, puzzle.CollectedCount);
        }

        // ----------------------------------------------------------------
        // TC-24: Duplicate item ignored
        // ----------------------------------------------------------------

        [Test]
        public void ItemCollection_DuplicateItem_Ignored()
        {
            var puzzle = new ItemCollectionPuzzle(0, 1, new[] { "key_a", "key_b" });
            puzzle.Activate();

            puzzle.SubmitItem(1, "key_a");
            Assert.IsFalse(puzzle.SubmitItem(1, "key_a")); // duplicate
            Assert.AreEqual(1, puzzle.CollectedCount);
        }

        // ----------------------------------------------------------------
        // TC-25: TrySolve delegates to SubmitItem
        // ----------------------------------------------------------------

        [Test]
        public void ItemCollection_TrySolve_DelegatesToSubmitItem()
        {
            var puzzle = new ItemCollectionPuzzle(0, 1, new[] { "key_a" });
            puzzle.Activate();

            Assert.IsTrue(puzzle.TrySolve(1, "key_a"));
            Assert.IsTrue(puzzle.IsSolved);
        }

        // ----------------------------------------------------------------
        // TC-26: Progress tracking
        // ----------------------------------------------------------------

        [Test]
        public void ItemCollection_Progress_TrackedCorrectly()
        {
            PuzzleProgressEvent lastProgress = default;
            EventBus.Subscribe<PuzzleProgressEvent>(evt => lastProgress = evt);

            var puzzle = new ItemCollectionPuzzle(0, 1, new[] { "a", "b", "c" });
            puzzle.Activate();

            puzzle.SubmitItem(1, "a");
            Assert.AreEqual(1f / 3f, lastProgress.Progress, 0.01f);

            puzzle.SubmitItem(1, "b");
            Assert.AreEqual(2f / 3f, lastProgress.Progress, 0.01f);

            puzzle.SubmitItem(1, "c");
            Assert.AreEqual(1f, lastProgress.Progress, 0.01f);
        }

        // ----------------------------------------------------------------
        // TC-27: PuzzleType enum values
        // ----------------------------------------------------------------

        [Test]
        public void PuzzleType_HasExpectedValues()
        {
            Assert.AreEqual(4, System.Enum.GetValues(typeof(PuzzleType)).Length);
        }

        // ----------------------------------------------------------------
        // TC-28: PuzzleState enum values
        // ----------------------------------------------------------------

        [Test]
        public void PuzzleState_HasExpectedValues()
        {
            Assert.AreEqual(5, System.Enum.GetValues(typeof(PuzzleState)).Length);
        }

        // ----------------------------------------------------------------
        // TC-29: Cannot interact with solved puzzle
        // ----------------------------------------------------------------

        [Test]
        public void SolvedPuzzle_CannotInteract()
        {
            var puzzle = new CodeLockPuzzle(0, 1, "1234");
            puzzle.Activate();
            puzzle.Solve(1);

            Assert.IsFalse(puzzle.TrySolve(1, "1234"));
            Assert.IsFalse(puzzle.StartInteraction(1));
        }

        // ----------------------------------------------------------------
        // TC-30: Reset allows re-attempt
        // ----------------------------------------------------------------

        [Test]
        public void Reset_AllowsReattempt()
        {
            var puzzle = new CodeLockPuzzle(0, 1, "1234", maxAttempts: 1);
            puzzle.Activate();

            puzzle.TrySolve(1, "0000"); // fails
            Assert.AreEqual(PuzzleState.Failed, puzzle.State);

            puzzle.Reset();
            Assert.AreEqual(PuzzleState.Available, puzzle.State);

            // Note: attempts counter doesn't reset — that's by design
        }

        // ====================================================================
        // SequencePuzzle tests
        // ====================================================================

        [Test]
        public void Sequence_CorrectOrder_Solves()
        {
            var puzzle = new SequencePuzzle(0, 1, new[] { "step_a", "step_b", "step_c" });
            puzzle.Activate();

            Assert.IsFalse(puzzle.PerformStep(1, "step_a"));
            Assert.IsFalse(puzzle.PerformStep(1, "step_b"));
            Assert.IsTrue(puzzle.PerformStep(1, "step_c"));
            Assert.IsTrue(puzzle.IsSolved);
        }

        [Test]
        public void Sequence_WrongOrder_ResetsProgress()
        {
            var puzzle = new SequencePuzzle(0, 1, new[] { "step_a", "step_b", "step_c" }, resetOnWrong: true);
            puzzle.Activate();

            puzzle.PerformStep(1, "step_a");
            Assert.AreEqual(1, puzzle.CurrentStep);

            puzzle.PerformStep(1, "wrong");
            Assert.AreEqual(0, puzzle.CurrentStep);
        }

        [Test]
        public void Sequence_WrongOrder_NoReset_PreservesProgress()
        {
            var puzzle = new SequencePuzzle(0, 1, new[] { "step_a", "step_b", "step_c" }, resetOnWrong: false);
            puzzle.Activate();

            puzzle.PerformStep(1, "step_a");
            Assert.AreEqual(1, puzzle.CurrentStep);

            puzzle.PerformStep(1, "wrong");
            Assert.AreEqual(1, puzzle.CurrentStep); // Not reset
        }

        [Test]
        public void Sequence_StepCount_Tracked()
        {
            var puzzle = new SequencePuzzle(0, 1, new[] { "a", "b", "c", "d" });
            Assert.AreEqual(4, puzzle.StepCount);
        }

        [Test]
        public void Sequence_ExpectedNextStep_ReturnsCorrect()
        {
            var puzzle = new SequencePuzzle(0, 1, new[] { "a", "b", "c" });
            puzzle.Activate();

            Assert.AreEqual("a", puzzle.ExpectedNextStep);
            puzzle.PerformStep(1, "a");
            Assert.AreEqual("b", puzzle.ExpectedNextStep);
            puzzle.PerformStep(1, "b");
            Assert.AreEqual("c", puzzle.ExpectedNextStep);
        }

        [Test]
        public void Sequence_Progress_TrackedCorrectly()
        {
            PuzzleProgressEvent lastProgress = default;
            EventBus.Subscribe<PuzzleProgressEvent>(evt => lastProgress = evt);

            var puzzle = new SequencePuzzle(0, 1, new[] { "a", "b", "c" });
            puzzle.Activate();

            puzzle.PerformStep(1, "a");
            Assert.AreEqual(1f / 3f, lastProgress.Progress, 0.01f);

            puzzle.PerformStep(1, "b");
            Assert.AreEqual(2f / 3f, lastProgress.Progress, 0.01f);

            puzzle.PerformStep(1, "c");
            Assert.AreEqual(1f, lastProgress.Progress, 0.01f);
        }

        [Test]
        public void Sequence_Type_ReturnsSequence()
        {
            var puzzle = new SequencePuzzle(0, 1, new[] { "a" });
            Assert.AreEqual(PuzzleType.Sequence, puzzle.Type);
        }

        [Test]
        public void Sequence_TrySolve_DelegatesToPerformStep()
        {
            var puzzle = new SequencePuzzle(0, 1, new[] { "a", "b" });
            puzzle.Activate();

            Assert.IsFalse(puzzle.TrySolve(1, "a"));
            Assert.IsTrue(puzzle.TrySolve(1, "b"));
            Assert.IsTrue(puzzle.IsSolved);
        }

        [Test]
        public void Sequence_SingleStep_SolvesImmediately()
        {
            var puzzle = new SequencePuzzle(0, 1, new[] { "only_step" });
            puzzle.Activate();

            Assert.IsTrue(puzzle.PerformStep(1, "only_step"));
            Assert.IsTrue(puzzle.IsSolved);
        }

        // ====================================================================
        // EnvironmentalPuzzle tests
        // ====================================================================

        [Test]
        public void Environmental_AllTargets_Solves()
        {
            var puzzle = new EnvironmentalPuzzle(0, 1, new[] { "lever_a", "lever_b", "lever_c" });
            puzzle.Activate();

            Assert.IsFalse(puzzle.ActivateTarget(1, "lever_a"));
            Assert.IsFalse(puzzle.ActivateTarget(1, "lever_b"));
            Assert.IsTrue(puzzle.ActivateTarget(1, "lever_c"));
            Assert.IsTrue(puzzle.IsSolved);
        }

        [Test]
        public void Environmental_OrderDoesNotMatter()
        {
            var puzzle = new EnvironmentalPuzzle(0, 1, new[] { "a", "b", "c" });
            puzzle.Activate();

            // Reverse order still works
            puzzle.ActivateTarget(1, "c");
            puzzle.ActivateTarget(1, "b");
            Assert.IsTrue(puzzle.ActivateTarget(1, "a"));
        }

        [Test]
        public void Environmental_WrongTarget_Ignored()
        {
            var puzzle = new EnvironmentalPuzzle(0, 1, new[] { "lever_a" });
            puzzle.Activate();

            Assert.IsFalse(puzzle.ActivateTarget(1, "wrong_target"));
            Assert.AreEqual(0, puzzle.ActivatedCount);
        }

        [Test]
        public void Environmental_DuplicateTarget_Ignored()
        {
            var puzzle = new EnvironmentalPuzzle(0, 1, new[] { "a", "b" });
            puzzle.Activate();

            puzzle.ActivateTarget(1, "a");
            Assert.IsFalse(puzzle.ActivateTarget(1, "a")); // duplicate
            Assert.AreEqual(1, puzzle.ActivatedCount);
        }

        [Test]
        public void Environmental_TargetCount_Tracked()
        {
            var puzzle = new EnvironmentalPuzzle(0, 1, new[] { "a", "b", "c", "d" });
            Assert.AreEqual(4, puzzle.TargetCount);
        }

        [Test]
        public void Environmental_ActivatedCount_Tracked()
        {
            var puzzle = new EnvironmentalPuzzle(0, 1, new[] { "a", "b", "c" });
            puzzle.Activate();

            Assert.AreEqual(0, puzzle.ActivatedCount);
            puzzle.ActivateTarget(1, "a");
            Assert.AreEqual(1, puzzle.ActivatedCount);
            puzzle.ActivateTarget(1, "b");
            Assert.AreEqual(2, puzzle.ActivatedCount);
        }

        [Test]
        public void Environmental_IsTargetActivated_Works()
        {
            var puzzle = new EnvironmentalPuzzle(0, 1, new[] { "a", "b" });
            puzzle.Activate();

            Assert.IsFalse(puzzle.IsTargetActivated("a"));
            puzzle.ActivateTarget(1, "a");
            Assert.IsTrue(puzzle.IsTargetActivated("a"));
            Assert.IsFalse(puzzle.IsTargetActivated("b"));
        }

        [Test]
        public void Environmental_Hints_Works()
        {
            var hints = new Dictionary<string, string>
            {
                { "lever_a", "在角落里" },
                { "lever_b", "在天花板上" }
            };
            var puzzle = new EnvironmentalPuzzle(0, 1, new[] { "lever_a", "lever_b" }, hints);

            Assert.AreEqual("在角落里", puzzle.GetHint("lever_a"));
            Assert.AreEqual("在天花板上", puzzle.GetHint("lever_b"));
            Assert.IsNull(puzzle.GetHint("nonexistent"));
        }

        [Test]
        public void Environmental_Progress_TrackedCorrectly()
        {
            PuzzleProgressEvent lastProgress = default;
            EventBus.Subscribe<PuzzleProgressEvent>(evt => lastProgress = evt);

            var puzzle = new EnvironmentalPuzzle(0, 1, new[] { "a", "b", "c" });
            puzzle.Activate();

            puzzle.ActivateTarget(1, "a");
            Assert.AreEqual(1f / 3f, lastProgress.Progress, 0.01f);

            puzzle.ActivateTarget(1, "b");
            Assert.AreEqual(2f / 3f, lastProgress.Progress, 0.01f);

            puzzle.ActivateTarget(1, "c");
            Assert.AreEqual(1f, lastProgress.Progress, 0.01f);
        }

        [Test]
        public void Environmental_Type_ReturnsEnvironmental()
        {
            var puzzle = new EnvironmentalPuzzle(0, 1, new[] { "a" });
            Assert.AreEqual(PuzzleType.Environmental, puzzle.Type);
        }

        [Test]
        public void Environmental_TrySolve_DelegatesToActivateTarget()
        {
            var puzzle = new EnvironmentalPuzzle(0, 1, new[] { "a", "b" });
            puzzle.Activate();

            Assert.IsFalse(puzzle.TrySolve(1, "a"));
            Assert.IsTrue(puzzle.TrySolve(1, "b"));
            Assert.IsTrue(puzzle.IsSolved);
        }

        [Test]
        public void Environmental_RequiredTargets_ReturnsAll()
        {
            var puzzle = new EnvironmentalPuzzle(0, 1, new[] { "a", "b", "c" });
            var targets = puzzle.RequiredTargets.ToList();
            Assert.AreEqual(3, targets.Count);
            Assert.Contains("a", targets);
            Assert.Contains("b", targets);
            Assert.Contains("c", targets);
        }

        [Test]
        public void Environmental_ActivatedTargets_ReturnsActivated()
        {
            var puzzle = new EnvironmentalPuzzle(0, 1, new[] { "a", "b", "c" });
            puzzle.Activate();

            puzzle.ActivateTarget(1, "a");
            puzzle.ActivateTarget(1, "c");

            var activated = puzzle.ActivatedTargets.ToList();
            Assert.AreEqual(2, activated.Count);
            Assert.Contains("a", activated);
            Assert.Contains("c", activated);
        }
    }
}
