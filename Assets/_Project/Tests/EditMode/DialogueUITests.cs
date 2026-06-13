// ============================================================================
// DialogueUITests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for DialogueUI dialogue tree playback.
// Run via Unity Test Runner (EditMode).
// ============================================================================

using System.Collections.Generic;
using NUnit.Framework;
using LastMetro.UI;
using LastMetro.Events;
using LastMetro.Foundation;

namespace LastMetro.Tests
{
    [TestFixture]
    public class DialogueUITests
    {
        private DialogueUI _dialogue;

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
            _dialogue = new DialogueUI();
        }

        // ----------------------------------------------------------------
        // Helper: creates a simple linear dialogue
        // ----------------------------------------------------------------

        private DialogueTree CreateLinearDialogue()
        {
            var tree = new DialogueTree { DialogueId = "test", StartNodeId = "n1" };

            tree.Nodes["n1"] = new DialogueNode
            {
                NodeId = "n1",
                Lines = new List<DialogueLine>
                {
                    new("guide", "向导", "你好，欢迎来到地铁站。"),
                    new("guide", "向导", "请小心异常。")
                },
                NextNodeId = "n2"
            };

            tree.Nodes["n2"] = new DialogueNode
            {
                NodeId = "n2",
                Lines = new List<DialogueLine>
                {
                    new("guide", "向导", "祝你好运。")
                }
                // No NextNodeId = end
            };

            return tree;
        }

        private DialogueTree CreateBranchingDialogue()
        {
            var tree = new DialogueTree { DialogueId = "branch", StartNodeId = "q1" };

            tree.Nodes["q1"] = new DialogueNode
            {
                NodeId = "q1",
                Lines = new List<DialogueLine>
                {
                    new("guide", "向导", "你想走哪条路？")
                },
                Choices = new List<DialogueChoice>
                {
                    new("left", "左边的通道", "left_path"),
                    new("right", "右边的通道", "right_path")
                }
            };

            tree.Nodes["left_path"] = new DialogueNode
            {
                NodeId = "left_path",
                Lines = new List<DialogueLine>
                {
                    new("guide", "向导", "你选择了左边。")
                }
            };

            tree.Nodes["right_path"] = new DialogueNode
            {
                NodeId = "right_path",
                Lines = new List<DialogueLine>
                {
                    new("guide", "向导", "你选择了右边。")
                }
            };

            return tree;
        }

        // ----------------------------------------------------------------
        // TC-01: Start dialogue
        // ----------------------------------------------------------------

        [Test]
        public void StartDialogue_SetsActive()
        {
            Assert.IsTrue(_dialogue.StartDialogue(CreateLinearDialogue()));
            Assert.IsTrue(_dialogue.IsActive);
        }

        // ----------------------------------------------------------------
        // TC-02: Start dialogue publishes event
        // ----------------------------------------------------------------

        [Test]
        public void StartDialogue_PublishesStartedEvent()
        {
            DialogueStartedEvent received = default;
            EventBus.Subscribe<DialogueStartedEvent>(evt => received = evt);

            _dialogue.StartDialogue(CreateLinearDialogue());

            Assert.AreEqual("test", received.DialogueId);
        }

        // ----------------------------------------------------------------
        // TC-03: Start null dialogue returns false
        // ----------------------------------------------------------------

        [Test]
        public void StartDialogue_Null_ReturnsFalse()
        {
            Assert.IsFalse(_dialogue.StartDialogue(null));
            Assert.IsFalse(_dialogue.IsActive);
        }

        // ----------------------------------------------------------------
        // TC-04: Start empty dialogue returns false
        // ----------------------------------------------------------------

        [Test]
        public void StartDialogue_Empty_ReturnsFalse()
        {
            var tree = new DialogueTree { DialogueId = "empty", StartNodeId = "n1" };
            Assert.IsFalse(_dialogue.StartDialogue(tree));
        }

        // ----------------------------------------------------------------
        // TC-05: First line is typewriting
        // ----------------------------------------------------------------

        [Test]
        public void StartDialogue_FirstLineIsTypewriting()
        {
            _dialogue.StartDialogue(CreateLinearDialogue());
            Assert.IsTrue(_dialogue.IsTypewriting);
        }

        // ----------------------------------------------------------------
        // TC-06: Advance completes typewriter
        // ----------------------------------------------------------------

        [Test]
        public void Advance_CompletesTypewriter()
        {
            _dialogue.StartDialogue(CreateLinearDialogue());
            Assert.IsTrue(_dialogue.IsTypewriting);

            _dialogue.Advance(); // complete typewriter
            Assert.IsFalse(_dialogue.IsTypewriting);
        }

        // ----------------------------------------------------------------
        // TC-07: Second advance moves to next line
        // ----------------------------------------------------------------

        [Test]
        public void Advance_SecondAdvance_NextLine()
        {
            _dialogue.StartDialogue(CreateLinearDialogue());
            _dialogue.Advance(); // complete line 1 typewriter
            _dialogue.Advance(); // start line 2

            Assert.IsTrue(_dialogue.IsTypewriting);
            Assert.AreEqual("请小心异常。", _dialogue.CurrentText);
        }

        // ----------------------------------------------------------------
        // TC-08: Advance through node transitions
        // ----------------------------------------------------------------

        [Test]
        public void Advance_NodeTransition()
        {
            _dialogue.StartDialogue(CreateLinearDialogue());
            _dialogue.Advance(); // complete line 1
            _dialogue.Advance(); // start line 2
            _dialogue.Advance(); // complete line 2
            _dialogue.Advance(); // advance to node n2

            Assert.IsTrue(_dialogue.IsActive);
            Assert.AreEqual("祝你好运。", _dialogue.CurrentText);
        }

        // ----------------------------------------------------------------
        // TC-09: Advance past last line ends dialogue
        // ----------------------------------------------------------------

        [Test]
        public void Advance_PastLastLine_EndsDialogue()
        {
            _dialogue.StartDialogue(CreateLinearDialogue());
            _dialogue.Advance(); // complete line 1
            _dialogue.Advance(); // start line 2
            _dialogue.Advance(); // complete line 2
            _dialogue.Advance(); // to node n2
            _dialogue.Advance(); // complete n2 line 1
            _dialogue.Advance(); // end

            Assert.IsFalse(_dialogue.IsActive);
        }

        // ----------------------------------------------------------------
        // TC-10: EndDialogue publishes event
        // ----------------------------------------------------------------

        [Test]
        public void EndDialogue_PublishesEvent()
        {
            DialogueEndedEvent received = default;
            EventBus.Subscribe<DialogueEndedEvent>(evt => received = evt);

            _dialogue.StartDialogue(CreateLinearDialogue());
            _dialogue.EndDialogue();

            Assert.AreEqual("test", received.DialogueId);
        }

        // ----------------------------------------------------------------
        // TC-11: EndDialogue when not active — no-op
        // ----------------------------------------------------------------

        [Test]
        public void EndDialogue_NotActive_NoOp()
        {
            DialogueEndedEvent received = default;
            EventBus.Subscribe<DialogueEndedEvent>(evt => received = evt);

            _dialogue.EndDialogue();

            Assert.AreEqual(default(DialogueEndedEvent), received);
        }

        // ----------------------------------------------------------------
        // TC-12: SkipTypewriter completes instantly
        // ----------------------------------------------------------------

        [Test]
        public void SkipTypewriter_CompletesInstantly()
        {
            _dialogue.StartDialogue(CreateLinearDialogue());
            Assert.IsTrue(_dialogue.IsTypewriting);

            _dialogue.SkipTypewriter();

            Assert.IsFalse(_dialogue.IsTypewriting);
            Assert.AreEqual(1f, _dialogue.TypewriterProgress, 0.01f);
        }

        // ----------------------------------------------------------------
        // TC-13: Branching dialogue — shows choices
        // ----------------------------------------------------------------

        [Test]
        public void BranchingDialogue_ShowsChoices()
        {
            DialogueChoicesEvent received = default;
            EventBus.Subscribe<DialogueChoicesEvent>(evt => received = evt);

            _dialogue.StartDialogue(CreateBranchingDialogue());
            _dialogue.Advance(); // complete typewriter
            _dialogue.Advance(); // end of lines, show choices

            Assert.IsTrue(_dialogue.HasChoices);
            Assert.IsNotNull(received.Choices);
            Assert.AreEqual(2, received.Choices.Count);
        }

        // ----------------------------------------------------------------
        // TC-14: SelectChoice navigates to chosen node
        // ----------------------------------------------------------------

        [Test]
        public void SelectChoice_NavigatesToNode()
        {
            _dialogue.StartDialogue(CreateBranchingDialogue());
            _dialogue.Advance(); // complete typewriter
            _dialogue.Advance(); // show choices

            Assert.IsTrue(_dialogue.SelectChoice("left"));
            Assert.AreEqual("你选择了左边。", _dialogue.CurrentText);
        }

        // ----------------------------------------------------------------
        // TC-15: SelectChoice by index
        // ----------------------------------------------------------------

        [Test]
        public void SelectChoice_ByIndex_Works()
        {
            _dialogue.StartDialogue(CreateBranchingDialogue());
            _dialogue.Advance();
            _dialogue.Advance();

            Assert.IsTrue(_dialogue.SelectChoice(1)); // right
            Assert.AreEqual("你选择了右边。", _dialogue.CurrentText);
        }

        // ----------------------------------------------------------------
        // TC-16: SelectChoice invalid returns false
        // ----------------------------------------------------------------

        [Test]
        public void SelectChoice_Invalid_ReturnsFalse()
        {
            _dialogue.StartDialogue(CreateBranchingDialogue());
            _dialogue.Advance();
            _dialogue.Advance();

            Assert.IsFalse(_dialogue.SelectChoice("nonexistent"));
        }

        // ----------------------------------------------------------------
        // TC-17: SelectChoice out of range returns false
        // ----------------------------------------------------------------

        [Test]
        public void SelectChoice_OutOfRange_ReturnsFalse()
        {
            _dialogue.StartDialogue(CreateBranchingDialogue());
            _dialogue.Advance();
            _dialogue.Advance();

            Assert.IsFalse(_dialogue.SelectChoice(5));
        }

        // ----------------------------------------------------------------
        // TC-18: DialogueLineEvent published on typewriter start
        // ----------------------------------------------------------------

        [Test]
        public void StartDialogue_PublishesLineEvent()
        {
            DialogueLineEvent received = default;
            EventBus.Subscribe<DialogueLineEvent>(evt => received = evt);

            _dialogue.StartDialogue(CreateLinearDialogue());

            Assert.AreEqual("guide", received.SpeakerId);
            Assert.AreEqual("向导", received.SpeakerName);
            Assert.AreEqual("你好，欢迎来到地铁站。", received.Text);
        }

        // ----------------------------------------------------------------
        // TC-19: Update advances typewriter
        // ----------------------------------------------------------------

        [Test]
        public void Update_AdvancesTypewriter()
        {
            _dialogue.StartDialogue(CreateLinearDialogue());

            float progressBefore = _dialogue.TypewriterProgress;
            _dialogue.Update(0.5f); // half second
            float progressAfter = _dialogue.TypewriterProgress;

            Assert.Greater(progressAfter, progressBefore);
        }

        // ----------------------------------------------------------------
        // TC-20: RevealedText grows with typewriter
        // ----------------------------------------------------------------

        [Test]
        public void RevealedText_GrowsWithTypewriter()
        {
            _dialogue.StartDialogue(CreateLinearDialogue());

            _dialogue.SkipTypewriter();
            string revealed = _dialogue.RevealedText;

            Assert.AreEqual("你好，欢迎来到地铁站。", revealed);
        }

        // ----------------------------------------------------------------
        // TC-21: DialogueLine data
        // ----------------------------------------------------------------

        [Test]
        public void DialogueLine_DefaultValues()
        {
            var line = new DialogueLine();
            Assert.AreEqual(30f, line.TypewriterSpeed);
            Assert.AreEqual(0.5f, line.PauseAfter);
            Assert.AreEqual("neutral", line.Emotion);
        }

        // ----------------------------------------------------------------
        // TC-22: DialogueNode HasChoices
        // ----------------------------------------------------------------

        [Test]
        public void DialogueNode_HasChoices_Correct()
        {
            var node = new DialogueNode();
            Assert.IsFalse(node.HasChoices);

            node.Choices = new List<DialogueChoice> { new("c1", "text", "next") };
            Assert.IsTrue(node.HasChoices);
        }

        // ----------------------------------------------------------------
        // TC-23: DialogueNode IsEnd
        // ----------------------------------------------------------------

        [Test]
        public void DialogueNode_IsEnd_Correct()
        {
            var node1 = new DialogueNode { NextNodeId = "next" };
            Assert.IsFalse(node1.IsEnd);

            var node2 = new DialogueNode();
            Assert.IsTrue(node2.IsEnd);
        }

        // ----------------------------------------------------------------
        // TC-24: Auto-play advances automatically
        // ----------------------------------------------------------------

        [Test]
        public void AutoPlay_AdvancesAutomatically()
        {
            _dialogue.SetAutoPlay(true, 0.5f);
            _dialogue.StartDialogue(CreateLinearDialogue());

            _dialogue.SkipTypewriter(); // complete line 1
            _dialogue.Update(0.6f);     // wait past auto-play delay

            // Should have advanced to line 2
            Assert.AreEqual("请小心异常。", _dialogue.CurrentText);
        }
    }
}
