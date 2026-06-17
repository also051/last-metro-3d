namespace LastMetro.Tests.EditMode
{
    using NUnit.Framework;
    using LastMetro.Core;
    using LastMetro.Interaction;
    using LastMetro.Station;
    using UnityEngine;

    public class InteractionIntegrationTests
    {
        private StationRuntime CreateRuntime()
        {
            var config = ScriptableObject.CreateInstance<StationConfig>();
            config.gridWidth = 10;
            config.gridHeight = 10;
            config.roomCount = 6;
            config.puzzleDensity = 1.0f;
            config.anomalyIntensity = 0.5f;
            config.seed = 42;

            var gen = new StationGenerator(config);
            var layout = gen.Generate();
            var anomalySystem = new AnomalySystem(config.anomalyIntensity, config.seed);
            var ruleSystem = new RuleSystem();

            return new StationRuntime(config, layout, anomalySystem, ruleSystem);
        }

        [Test]
        public void StationRuntime_HasInteractionManager()
        {
            var runtime = CreateRuntime();
            Assert.IsNotNull(runtime.Interactions);
        }

        [Test]
        public void StationRuntime_InteractionManager_IsEmpty()
        {
            var runtime = CreateRuntime();
            Assert.AreEqual(0, runtime.Interactions.RegisteredCount);
        }

        [Test]
        public void PuzzleInteractable_CanInteract_WhenAvailable()
        {
            var runtime = CreateRuntime();
            runtime.Initialize();
            var puzzles = runtime.Puzzles;
            Assert.IsTrue(puzzles.Count > 0, "Should have at least one puzzle");

            var puzzle = puzzles[0];
            var interactable = new PuzzleInteractable(puzzle);
            Assert.IsTrue(interactable.CanInteract());
        }

        [Test]
        public void PuzzleInteractable_CannotInteract_WhenInactive()
        {
            // Create a puzzle but don't activate it
            var puzzle = new CodeLockPuzzle(99, 1, "1234", 3);
            var interactable = new PuzzleInteractable(puzzle);
            Assert.IsFalse(interactable.CanInteract());
        }

        [Test]
        public void PuzzleInteractable_OnInteract_StartsPuzzle()
        {
            var puzzle = new CodeLockPuzzle(99, 1, "1234", 3);
            puzzle.Activate();
            var interactable = new PuzzleInteractable(puzzle);
            interactable.OnInteract();
            Assert.AreEqual(PuzzleState.InProgress, puzzle.State);
        }

        [Test]
        public void PuzzleInteractable_Prompt_Available()
        {
            var puzzle = new CodeLockPuzzle(99, 1, "1234", 3);
            puzzle.Activate();
            var interactable = new PuzzleInteractable(puzzle);
            Assert.AreEqual("开始解谜", interactable.InteractionPrompt);
        }

        [Test]
        public void PuzzleInteractable_Prompt_InProgress()
        {
            var puzzle = new CodeLockPuzzle(99, 1, "1234", 3);
            puzzle.Activate();
            puzzle.StartInteraction(0);
            var interactable = new PuzzleInteractable(puzzle);
            Assert.AreEqual("继续解谜", interactable.InteractionPrompt);
        }

        [Test]
        public void AnomalyInteractable_CanInteract_WhenActive()
        {
            var anomalySystem = new AnomalySystem(1.0f, 42);
            var anomaly = anomalySystem.InjectAnomaly(AnomalyType.Visual, AnomalySeverity.Minor, 1);
            anomalySystem.ActivateInRoom(1);

            var interactable = new AnomalyInteractable(anomaly, anomalySystem);
            Assert.IsTrue(interactable.CanInteract());
        }

        [Test]
        public void AnomalyInteractable_CannotInteract_WhenDormant()
        {
            var anomalySystem = new AnomalySystem(1.0f, 42);
            var anomaly = anomalySystem.InjectAnomaly(AnomalyType.Visual, AnomalySeverity.Minor, 1);

            var interactable = new AnomalyInteractable(anomaly, anomalySystem);
            Assert.IsFalse(interactable.CanInteract());
        }

        [Test]
        public void AnomalyInteractable_OnInteract_Detects()
        {
            var anomalySystem = new AnomalySystem(1.0f, 42);
            var anomaly = anomalySystem.InjectAnomaly(AnomalyType.Visual, AnomalySeverity.Minor, 1);
            anomalySystem.ActivateInRoom(1);

            var interactable = new AnomalyInteractable(anomaly, anomalySystem);
            interactable.OnInteract();
            Assert.AreEqual(AnomalyInstanceState.Detected, anomaly.State);
        }

        [Test]
        public void AnomalyInteractable_Prompt_Active()
        {
            var anomalySystem = new AnomalySystem(1.0f, 42);
            var anomaly = anomalySystem.InjectAnomaly(AnomalyType.Visual, AnomalySeverity.Minor, 1);
            anomalySystem.ActivateInRoom(1);

            var interactable = new AnomalyInteractable(anomaly, anomalySystem);
            Assert.AreEqual("调查异常", interactable.InteractionPrompt);
        }

        [Test]
        public void AnomalyInteractable_Prompt_Detected()
        {
            var anomalySystem = new AnomalySystem(1.0f, 42);
            var anomaly = anomalySystem.InjectAnomaly(AnomalyType.Visual, AnomalySeverity.Minor, 1);
            anomalySystem.ActivateInRoom(1);
            anomalySystem.Detect(anomaly.AnomalyId);

            var interactable = new AnomalyInteractable(anomaly, anomalySystem);
            Assert.AreEqual("处理异常", interactable.InteractionPrompt);
        }

        [Test]
        public void RegisterInteractable_WithStationRuntime()
        {
            var runtime = CreateRuntime();
            runtime.Initialize();

            // Register a door interactable (doesn't depend on puzzles)
            var door = new DoorInteractable(doorId: 1);
            runtime.Interactions.Register(door);

            Assert.AreEqual(1, runtime.Interactions.RegisteredCount);
        }
    }
}
