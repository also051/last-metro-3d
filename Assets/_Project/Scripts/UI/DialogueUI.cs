// ============================================================================
// DialogueUI.cs — Last Metro UI System
// ============================================================================
// Dialogue system — manages dialogue line queue, typewriter effect timing,
// branch choices, and auto-play/skip. Pure logic — view layer renders.
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using LastMetro.Events;
using LastMetro.Foundation;
using UnityEngine;

namespace LastMetro.UI
{
    /// <summary>
    /// A single dialogue line.
    /// </summary>
    [System.Serializable]
    public class DialogueLine
    {
        public string SpeakerId;        // 说话者ID
        public string SpeakerName;      // 显示名称
        public string Text;             // 对话文本
        public float TypewriterSpeed;   // 打字机速度（字符/秒）
        public float PauseAfter;        // 说完后暂停时间（秒）
        public string Emotion;          // 情绪标签（影响立绘）

        public DialogueLine()
        {
            TypewriterSpeed = 30f;
            PauseAfter = 0.5f;
            Emotion = "neutral";
        }

        public DialogueLine(string speakerId, string speakerName, string text)
        {
            SpeakerId = speakerId;
            SpeakerName = speakerName;
            Text = text;
            TypewriterSpeed = 30f;
            PauseAfter = 0.5f;
            Emotion = "neutral";
        }
    }

    /// <summary>
    /// A dialogue branch choice.
    /// </summary>
    [System.Serializable]
    public class DialogueChoice
    {
        public string ChoiceId;
        public string Text;
        public string NextNodeId;       // 跳转到哪个对话节点

        public DialogueChoice() { }

        public DialogueChoice(string choiceId, string text, string nextNodeId)
        {
            ChoiceId = choiceId;
            Text = text;
            NextNodeId = nextNodeId;
        }
    }

    /// <summary>
    /// A dialogue node — one or more lines, optionally followed by choices.
    /// </summary>
    [System.Serializable]
    public class DialogueNode
    {
        public string NodeId;
        public List<DialogueLine> Lines = new();
        public List<DialogueChoice> Choices = new();
        public string NextNodeId;       // 自动跳转（无选择时）

        public bool HasChoices => Choices != null && Choices.Count > 0;
        public bool IsEnd => string.IsNullOrEmpty(NextNodeId) && !HasChoices;
    }

    /// <summary>
    /// A complete dialogue tree.
    /// </summary>
    [System.Serializable]
    public class DialogueTree
    {
        public string DialogueId;
        public string StartNodeId;
        public Dictionary<string, DialogueNode> Nodes = new();

        public DialogueNode GetNode(string nodeId)
        {
            return Nodes.TryGetValue(nodeId, out var node) ? node : null;
        }
    }

    // ====================================================================
    // Events
    // ====================================================================

    public readonly struct DialogueStartedEvent
    {
        public readonly string DialogueId;

        public DialogueStartedEvent(string dialogueId)
        {
            DialogueId = dialogueId;
        }
    }

    public readonly struct DialogueLineEvent
    {
        public readonly string SpeakerId;
        public readonly string SpeakerName;
        public readonly string Text;
        public readonly string Emotion;
        public readonly float TypewriterSpeed;

        public DialogueLineEvent(string speakerId, string speakerName,
            string text, string emotion, float typewriterSpeed)
        {
            SpeakerId = speakerId;
            SpeakerName = speakerName;
            Text = text;
            Emotion = emotion;
            TypewriterSpeed = typewriterSpeed;
        }
    }

    public readonly struct DialogueChoicesEvent
    {
        public readonly IReadOnlyList<DialogueChoice> Choices;

        public DialogueChoicesEvent(IReadOnlyList<DialogueChoice> choices)
        {
            Choices = choices;
        }
    }

    public readonly struct DialogueEndedEvent
    {
        public readonly string DialogueId;

        public DialogueEndedEvent(string dialogueId)
        {
            DialogueId = dialogueId;
        }
    }

    // ====================================================================
    // DialogueUI
    // ====================================================================

    /// <summary>
    /// Manages dialogue playback state. View layer subscribes to events.
    /// </summary>
    public class DialogueUI
    {
        private DialogueTree _tree;
        private DialogueNode _currentNode;
        private int _currentLineIndex;
        private bool _isActive;
        private bool _isTypewriting;
        private float _typewriterProgress;
        private bool _isAutoPlay;
        private float _autoPlayDelay;
        private float _autoPlayTimer;

        // Injected time source
        private readonly System.Func<float> _getTime;

        public DialogueUI(System.Func<float> getTime = null)
        {
            _getTime = getTime ?? (() => Time.time);
        }

        // ----------------------------------------------------------------
        // State
        // ----------------------------------------------------------------

        public bool IsActive => _isActive;
        public bool IsTypewriting => _isTypewriting;
        public bool HasChoices => _currentNode?.HasChoices ?? false;
        public string CurrentSpeakerName => _currentNode?.Lines?[_currentLineIndex]?.SpeakerName ?? "";
        public string CurrentText => _currentNode?.Lines?[_currentLineIndex]?.Text ?? "";
        public float TypewriterProgress => _typewriterProgress;

        /// <summary>Characters revealed so far (for typewriter effect).</summary>
        public int RevealedCharacterCount
        {
            get
            {
                if (_currentNode == null) return 0;
                var line = _currentNode.Lines[_currentLineIndex];
                return Mathf.FloorToInt(_typewriterProgress * line.Text.Length);
            }
        }

        /// <summary>Substring of current text revealed so far.</summary>
        public string RevealedText
        {
            get
            {
                if (_currentNode == null) return "";
                var line = _currentNode.Lines[_currentLineIndex];
                int count = Mathf.FloorToInt(_typewriterProgress * line.Text.Length);
                return line.Text.Substring(0, Mathf.Min(count, line.Text.Length));
            }
        }

        // ----------------------------------------------------------------
        // Start / Stop
        // ----------------------------------------------------------------

        /// <summary>
        /// Starts a dialogue tree from the beginning.
        /// </summary>
        public bool StartDialogue(DialogueTree tree)
        {
            if (tree == null || tree.Nodes.Count == 0)
                return false;

            _tree = tree;
            _isActive = true;

            EventBus.Publish(new DialogueStartedEvent(tree.DialogueId));

            return GoToNode(tree.StartNodeId);
        }

        /// <summary>
        /// Force-ends the current dialogue.
        /// </summary>
        public void EndDialogue()
        {
            if (!_isActive) return;

            var dialogueId = _tree?.DialogueId;
            _tree = null;
            _currentNode = null;
            _isActive = false;
            _isTypewriting = false;

            if (dialogueId != null)
                EventBus.Publish(new DialogueEndedEvent(dialogueId));
        }

        // ----------------------------------------------------------------
        // Advance
        // ----------------------------------------------------------------

        /// <summary>
        /// Advances to next line or completes typewriter. Returns true if advanced.
        /// </summary>
        public bool Advance()
        {
            if (!_isActive || _currentNode == null) return false;

            // If typewriting, complete it instantly
            if (_isTypewriting)
            {
                _isTypewriting = false;
                _typewriterProgress = 1f;
                return true;
            }

            // Move to next line in node
            _currentLineIndex++;
            if (_currentLineIndex < _currentNode.Lines.Count)
            {
                StartTypewriter();
                return true;
            }

            // End of lines in this node
            if (_currentNode.HasChoices)
            {
                // Show choices — wait for SelectChoice()
                EventBus.Publish(new DialogueChoicesEvent(_currentNode.Choices.AsReadOnly()));
                return true;
            }

            // Auto-advance to next node
            if (!string.IsNullOrEmpty(_currentNode.NextNodeId))
            {
                return GoToNode(_currentNode.NextNodeId);
            }

            // End of dialogue
            EndDialogue();
            return true;
        }

        /// <summary>
        /// Selects a branch choice. Advances to the chosen node.
        /// </summary>
        public bool SelectChoice(string choiceId)
        {
            if (!_isActive || _currentNode == null || !_currentNode.HasChoices)
                return false;

            var choice = _currentNode.Choices.FirstOrDefault(c => c.ChoiceId == choiceId);
            if (choice == null) return false;

            return GoToNode(choice.NextNodeId);
        }

        /// <summary>
        /// Selects a branch choice by index.
        /// </summary>
        public bool SelectChoice(int index)
        {
            if (!_isActive || _currentNode == null || !_currentNode.HasChoices)
                return false;

            if (index < 0 || index >= _currentNode.Choices.Count)
                return false;

            return GoToNode(_currentNode.Choices[index].NextNodeId);
        }

        // ----------------------------------------------------------------
        // Update (call from game loop)
        // ----------------------------------------------------------------

        /// <summary>
        /// Updates typewriter progress and auto-play timer. Call per frame.
        /// </summary>
        public void Update(float deltaTime)
        {
            if (!_isActive) return;

            // Update typewriter
            if (_isTypewriting && _currentNode != null)
            {
                var line = _currentNode.Lines[_currentLineIndex];
                float charPerSecond = line.TypewriterSpeed;
                _typewriterProgress += (charPerSecond * deltaTime) / Mathf.Max(1, line.Text.Length);

                if (_typewriterProgress >= 1f)
                {
                    _typewriterProgress = 1f;
                    _isTypewriting = false;
                }
            }

            // Auto-play timer
            if (_isAutoPlay && !_isTypewriting && !HasChoices)
            {
                _autoPlayTimer += deltaTime;
                var line = _currentNode?.Lines?[_currentLineIndex];
                float delay = line?.PauseAfter ?? 0.5f;

                if (_autoPlayTimer >= delay)
                {
                    _autoPlayTimer = 0f;
                    Advance();
                }
            }
        }

        // ----------------------------------------------------------------
        // Settings
        // ----------------------------------------------------------------

        /// <summary>Enables/disables auto-play mode.</summary>
        public void SetAutoPlay(bool enabled, float delay = 1f)
        {
            _isAutoPlay = enabled;
            _autoPlayDelay = delay;
            _autoPlayTimer = 0f;
        }

        /// <summary>Skip to end of current line (complete typewriter).</summary>
        public void SkipTypewriter()
        {
            if (_isTypewriting)
            {
                _isTypewriting = false;
                _typewriterProgress = 1f;
            }
        }

        // ----------------------------------------------------------------
        // Internals
        // ----------------------------------------------------------------

        private bool GoToNode(string nodeId)
        {
            var node = _tree?.GetNode(nodeId);
            if (node == null)
            {
                EndDialogue();
                return false;
            }

            _currentNode = node;
            _currentLineIndex = 0;

            if (node.Lines.Count > 0)
            {
                StartTypewriter();
            }
            else if (node.HasChoices)
            {
                EventBus.Publish(new DialogueChoicesEvent(node.Choices.AsReadOnly()));
            }
            else
            {
                // Empty node — auto-advance or end
                if (!string.IsNullOrEmpty(node.NextNodeId))
                    return GoToNode(node.NextNodeId);
                EndDialogue();
            }

            return true;
        }

        private void StartTypewriter()
        {
            if (_currentNode == null || _currentLineIndex >= _currentNode.Lines.Count)
                return;

            var line = _currentNode.Lines[_currentLineIndex];
            _isTypewriting = true;
            _typewriterProgress = 0f;
            _autoPlayTimer = 0f;

            EventBus.Publish(new DialogueLineEvent(
                line.SpeakerId, line.SpeakerName, line.Text,
                line.Emotion, line.TypewriterSpeed));
        }
    }
}
