// ============================================================================
// TutorialManagerTests — 教程管理器测试
// ============================================================================

using NUnit.Framework;
using LastMetro.UI;

namespace LastMetro.Tests.EditMode
{
    [TestFixture]
    public sealed class TutorialManagerTests
    {
        private float _time;
        private TutorialManager _manager;

        [SetUp]
        public void SetUp()
        {
            _time = 0f;
            _manager = new TutorialManager(() => _time);
        }

        private TutorialSequence CreateSimpleSequence(string id = "test_seq", int steps = 3)
        {
            var seq = new TutorialSequence(id, "Test");
            for (int i = 0; i < steps; i++)
            {
                var step = new TutorialStep($"step_{i}")
                {
                    TitleKey = $"title_{i}",
                    CompletionTrigger = TutorialTrigger.OnAction($"action_{i}"),
                    CanBeSkipped = true
                };
                seq.Steps.Add(step);
            }
            return seq;
        }

        // ---- 注册 ----

        [Test]
        public void Register_CanStartSequence()
        {
            _manager.Register(CreateSimpleSequence());
            Assert.IsTrue(_manager.StartSequence("test_seq"));
        }

        [Test]
        public void Register_UnknownSequence_ReturnsFalse()
        {
            Assert.IsFalse(_manager.StartSequence("unknown"));
        }

        [Test]
        public void Unregister_RemovesSequence()
        {
            _manager.Register(CreateSimpleSequence());
            _manager.Unregister("test_seq");
            Assert.IsFalse(_manager.StartSequence("test_seq"));
        }

        // ---- 启动 ----

        [Test]
        public void StartSequence_ActivatesFirstStep()
        {
            _manager.Register(CreateSimpleSequence());
            _manager.StartSequence("test_seq");
            var current = _manager.GetCurrentStep("test_seq");
            Assert.IsNotNull(current);
            Assert.AreEqual("step_0", current.Id);
        }

        [Test]
        public void StartSequence_FiresStepActivatedEvent()
        {
            string activatedId = null;
            _manager.OnStepActivated += (_, step) => activatedId = step.Id;
            _manager.Register(CreateSimpleSequence());
            _manager.StartSequence("test_seq");
            Assert.AreEqual("step_0", activatedId);
        }

        [Test]
        public void StartSequence_Disabled_ReturnsFalse()
        {
            _manager.AllTutorialsDisabled = true;
            _manager.Register(CreateSimpleSequence());
            Assert.IsFalse(_manager.StartSequence("test_seq"));
        }

        [Test]
        public void StartSequence_AlreadyCompleted_ReturnsFalse()
        {
            _manager.Register(CreateSimpleSequence());
            _manager.StartSequence("test_seq");
            _manager.SkipSequence("test_seq");
            Assert.IsFalse(_manager.StartSequence("test_seq"));
        }

        [Test]
        public void StartSequence_DisabledSequence_ReturnsFalse()
        {
            _manager.Register(CreateSimpleSequence());
            _manager.DisableSequence("test_seq");
            Assert.IsFalse(_manager.StartSequence("test_seq"));
        }

        [Test]
        public void EnableSequence_ReEnables()
        {
            _manager.Register(CreateSimpleSequence());
            _manager.DisableSequence("test_seq");
            _manager.EnableSequence("test_seq");
            Assert.IsTrue(_manager.StartSequence("test_seq"));
        }

        // ---- 完成步骤 ----

        [Test]
        public void CompleteCurrentStep_AdvancesToNext()
        {
            _manager.Register(CreateSimpleSequence());
            _manager.StartSequence("test_seq");
            _manager.CompleteCurrentStep("test_seq");
            var current = _manager.GetCurrentStep("test_seq");
            Assert.AreEqual("step_1", current.Id);
        }

        [Test]
        public void CompleteCurrentStep_FiresEvent()
        {
            string completedId = null;
            _manager.OnStepCompleted += (_, step) => completedId = step.Id;
            _manager.Register(CreateSimpleSequence());
            _manager.StartSequence("test_seq");
            _manager.CompleteCurrentStep("test_seq");
            Assert.AreEqual("step_0", completedId);
        }

        [Test]
        public void CompleteCurrentStep_InvalidSequence_ReturnsFalse()
        {
            Assert.IsFalse(_manager.CompleteCurrentStep("unknown"));
        }

        [Test]
        public void CompleteCurrentStep_NoCurrentStep_ReturnsFalse()
        {
            _manager.Register(CreateSimpleSequence("seq1", 0));
            _manager.StartSequence("seq1");
            Assert.IsFalse(_manager.CompleteCurrentStep("seq1"));
        }

        [Test]
        public void CompleteAllSteps_CompletesSequence()
        {
            _manager.Register(CreateSimpleSequence("seq1", 2));
            _manager.StartSequence("seq1");
            _manager.CompleteCurrentStep("seq1");
            _manager.CompleteCurrentStep("seq1");
            Assert.IsTrue(_manager.IsSequenceCompleted("seq1"));
        }

        [Test]
        public void CompleteAllSteps_FiresSequenceCompletedEvent()
        {
            bool fired = false;
            _manager.OnSequenceCompleted += _ => fired = true;
            _manager.Register(CreateSimpleSequence("seq1", 2));
            _manager.StartSequence("seq1");
            _manager.CompleteCurrentStep("seq1");
            _manager.CompleteCurrentStep("seq1");
            Assert.IsTrue(fired);
        }

        // ---- 跳过步骤 ----

        [Test]
        public void SkipCurrentStep_MovesToNext()
        {
            _manager.Register(CreateSimpleSequence());
            _manager.StartSequence("test_seq");
            _manager.SkipCurrentStep("test_seq");
            var current = _manager.GetCurrentStep("test_seq");
            Assert.AreEqual("step_1", current.Id);
        }

        [Test]
        public void SkipCurrentStep_FiresEvent()
        {
            string skippedId = null;
            _manager.OnStepSkipped += (_, step) => skippedId = step.Id;
            _manager.Register(CreateSimpleSequence());
            _manager.StartSequence("test_seq");
            _manager.SkipCurrentStep("test_seq");
            Assert.AreEqual("step_0", skippedId);
        }

        [Test]
        public void SkipCurrentStep_CannotSkip_ReturnsFalse()
        {
            var seq = new TutorialSequence("seq1", "Test");
            var step = new TutorialStep("s1") { CanBeSkipped = false };
            seq.Steps.Add(step);
            _manager.Register(seq);
            _manager.StartSequence("seq1");
            Assert.IsFalse(_manager.SkipCurrentStep("seq1"));
        }

        [Test]
        public void SkipSequence_CompletesSequence()
        {
            _manager.Register(CreateSimpleSequence());
            _manager.StartSequence("test_seq");
            _manager.SkipSequence("test_seq");
            Assert.IsTrue(_manager.IsSequenceCompleted("test_seq"));
        }

        [Test]
        public void SkipSequence_FiresSequenceCompletedEvent()
        {
            bool fired = false;
            _manager.OnSequenceCompleted += _ => fired = true;
            _manager.Register(CreateSimpleSequence());
            _manager.StartSequence("test_seq");
            _manager.SkipSequence("test_seq");
            Assert.IsTrue(fired);
        }

        // ---- 触发 ----

        [Test]
        public void NotifyActionPerformed_CompletesMatchingStep()
        {
            _manager.Register(CreateSimpleSequence());
            _manager.StartSequence("test_seq");
            _manager.NotifyActionPerformed("action_0");
            var current = _manager.GetCurrentStep("test_seq");
            Assert.AreEqual("step_1", current.Id);
        }

        [Test]
        public void NotifyItemCollected_CompletesMatchingStep()
        {
            var seq = new TutorialSequence("seq1", "Test");
            seq.Steps.Add(new TutorialStep("s1")
            {
                CompletionTrigger = TutorialTrigger.OnItemCollected("key_item")
            });
            _manager.Register(seq);
            _manager.StartSequence("seq1");
            _manager.NotifyItemCollected("key_item");
            Assert.IsTrue(_manager.IsSequenceCompleted("seq1"));
        }

        [Test]
        public void NotifyRoomEntered_CompletesMatchingStep()
        {
            var seq = new TutorialSequence("seq1", "Test");
            seq.Steps.Add(new TutorialStep("s1")
            {
                CompletionTrigger = TutorialTrigger.OnRoomEntered("room_1")
            });
            _manager.Register(seq);
            _manager.StartSequence("seq1");
            _manager.NotifyRoomEntered("room_1");
            Assert.IsTrue(_manager.IsSequenceCompleted("seq1"));
        }

        [Test]
        public void NotifyAction_Disabled_DoesNothing()
        {
            _manager.Register(CreateSimpleSequence());
            _manager.StartSequence("test_seq");
            _manager.AllTutorialsDisabled = true;
            _manager.NotifyActionPerformed("action_0");
            var current = _manager.GetCurrentStep("test_seq");
            Assert.AreEqual("step_0", current.Id);
        }

        // ---- 时间触发 ----

        [Test]
        public void Tick_TimeTrigger_CompletesStep()
        {
            var seq = new TutorialSequence("seq1", "Test");
            seq.Steps.Add(new TutorialStep("s1")
            {
                CompletionTrigger = TutorialTrigger.OnTimeElapsed(5f)
            });
            _manager.Register(seq);
            _manager.StartSequence("seq1");
            _time = 6f;
            _manager.Tick(1f);
            Assert.IsTrue(_manager.IsSequenceCompleted("seq1"));
        }

        [Test]
        public void Tick_TimeTrigger_NotYet_DoesNotComplete()
        {
            var seq = new TutorialSequence("seq1", "Test");
            seq.Steps.Add(new TutorialStep("s1")
            {
                CompletionTrigger = TutorialTrigger.OnTimeElapsed(5f)
            });
            _manager.Register(seq);
            _manager.StartSequence("seq1");
            _time = 3f;
            _manager.Tick(1f);
            Assert.IsFalse(_manager.IsSequenceCompleted("seq1"));
        }

        // ---- 查询 ----

        [Test]
        public void GetStepState_Locked()
        {
            _manager.Register(CreateSimpleSequence());
            _manager.StartSequence("test_seq");
            Assert.AreEqual(TutorialStepState.Locked, _manager.GetStepState("test_seq", "step_2"));
        }

        [Test]
        public void GetStepState_Active()
        {
            _manager.Register(CreateSimpleSequence());
            _manager.StartSequence("test_seq");
            Assert.AreEqual(TutorialStepState.Active, _manager.GetStepState("test_seq", "step_0"));
        }

        [Test]
        public void GetStepState_Completed()
        {
            _manager.Register(CreateSimpleSequence());
            _manager.StartSequence("test_seq");
            _manager.CompleteCurrentStep("test_seq");
            Assert.AreEqual(TutorialStepState.Completed, _manager.GetStepState("test_seq", "step_0"));
        }

        [Test]
        public void GetStepState_Skipped()
        {
            _manager.Register(CreateSimpleSequence());
            _manager.StartSequence("test_seq");
            _manager.SkipCurrentStep("test_seq");
            Assert.AreEqual(TutorialStepState.Skipped, _manager.GetStepState("test_seq", "step_0"));
        }

        [Test]
        public void GetProgress_ReturnsCorrectRatio()
        {
            _manager.Register(CreateSimpleSequence("seq1", 4));
            _manager.StartSequence("seq1");
            _manager.CompleteCurrentStep("seq1");
            _manager.CompleteCurrentStep("seq1");
            Assert.AreEqual(0.5f, _manager.GetProgress("seq1"), 0.01f);
        }

        [Test]
        public void GetCurrentStep_UnknownSequence_ReturnsNull()
        {
            Assert.IsNull(_manager.GetCurrentStep("unknown"));
        }

        [Test]
        public void RestartSequence_Works()
        {
            _manager.Register(CreateSimpleSequence());
            _manager.StartSequence("test_seq");
            _manager.SkipSequence("test_seq");
            Assert.IsTrue(_manager.RestartSequence("test_seq"));
            Assert.IsFalse(_manager.IsSequenceCompleted("test_seq"));
        }

        // ---- 前置条件 ----

        [Test]
        public void Prerequisites_BlocksStep()
        {
            var seq = new TutorialSequence("seq1", "Test");
            seq.Steps.Add(new TutorialStep("s1") { CompletionTrigger = TutorialTrigger.OnAction("a1") });
            seq.Steps.Add(new TutorialStep("s2")
            {
                Prerequisites = new[] { "s1" },
                CompletionTrigger = TutorialTrigger.OnAction("a2")
            });
            _manager.Register(seq);
            _manager.StartSequence("seq1");
            // s2 should not be active yet
            var current = _manager.GetCurrentStep("seq1");
            Assert.AreEqual("s1", current.Id);
        }
    }
}
