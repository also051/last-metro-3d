// ============================================================================
// TutorialManager — 教程状态机
// 管理教程序列、步骤推进、触发条件检查
// ============================================================================

using System;
using System.Collections.Generic;
using LastMetro.Foundation;

namespace LastMetro.UI
{
    /// <summary>教程管理器</summary>
    public sealed class TutorialManager
    {
        private readonly Dictionary<string, TutorialSequence> _sequences = new Dictionary<string, TutorialSequence>();
        private readonly Dictionary<string, TutorialProgress> _progress = new Dictionary<string, TutorialProgress>();
        private readonly HashSet<string> _completedSequences = new HashSet<string>();
        private readonly HashSet<string> _disabledSequences = new HashSet<string>();
        private readonly Func<float> _getTime;
        private bool _allTutorialsDisabled;
        private string _activeSequenceId;

        public event Action<TutorialSequence, TutorialStep> OnStepActivated;
        public event Action<TutorialSequence, TutorialStep> OnStepCompleted;
        public event Action<TutorialSequence, TutorialStep> OnStepSkipped;
        public event Action<TutorialSequence> OnSequenceCompleted;
        public event Action<string> OnActionTriggered;
        public event Action<string> OnItemTriggered;
        public event Action<string> OnRoomTriggered;

        public bool AllTutorialsDisabled
        {
            get => _allTutorialsDisabled;
            set => _allTutorialsDisabled = value;
        }

        public string ActiveSequenceId => _activeSequenceId;
        public IReadOnlyCollection<string> CompletedSequences => _completedSequences;

        public TutorialManager(Func<float> getTime)
        {
            _getTime = getTime ?? throw new ArgumentNullException(nameof(getTime));
        }

        // ---- 注册 ----

        /// <summary>注册教程序列</summary>
        public void Register(TutorialSequence sequence)
        {
            if (sequence == null) return;
            _sequences[sequence.Id] = sequence;
        }

        /// <summary>移除序列</summary>
        public bool Unregister(string sequenceId)
        {
            return _sequences.Remove(sequenceId);
        }

        /// <summary>禁用指定序列</summary>
        public void DisableSequence(string sequenceId)
        {
            _disabledSequences.Add(sequenceId);
        }

        /// <summary>启用指定序列</summary>
        public void EnableSequence(string sequenceId)
        {
            _disabledSequences.Remove(sequenceId);
        }

        // ---- 启动 ----

        /// <summary>启动教程序列</summary>
        public bool StartSequence(string sequenceId)
        {
            if (_allTutorialsDisabled) return false;
            if (!_sequences.TryGetValue(sequenceId, out var sequence)) return false;
            if (_completedSequences.Contains(sequenceId)) return false;
            if (_disabledSequences.Contains(sequenceId)) return false;

            var progress = new TutorialProgress(sequenceId);
            progress.StartTime = _getTime();
            _progress[sequenceId] = progress;
            _activeSequenceId = sequenceId;

            // 激活第一个无前置条件的步骤
            ActivateNextStep(sequenceId);
            return true;
        }

        /// <summary>重新启动已完成的序列</summary>
        public bool RestartSequence(string sequenceId)
        {
            if (!_sequences.ContainsKey(sequenceId)) return false;
            _completedSequences.Remove(sequenceId);
            _progress.Remove(sequenceId);
            return StartSequence(sequenceId);
        }

        // ---- 步骤操作 ----

        /// <summary>完成当前步骤</summary>
        public bool CompleteCurrentStep(string sequenceId)
        {
            if (!_progress.TryGetValue(sequenceId, out var progress)) return false;
            if (progress.CurrentStepId == null) return false;
            if (!_sequences.TryGetValue(sequenceId, out var sequence)) return false;

            var step = sequence.GetStep(progress.CurrentStepId);
            if (step == null) return false;

            progress.CompletedSteps.Add(step.Id);
            progress.CurrentStepId = null;
            _progress[sequenceId] = progress;

            OnStepCompleted?.Invoke(sequence, step);

            // 检查序列是否完成
            if (IsSequenceFullyCompleted(sequence, progress))
            {
                CompleteSequence(sequenceId);
                return true;
            }

            // 激活下一步
            ActivateNextStep(sequenceId);
            return true;
        }

        /// <summary>跳过当前步骤</summary>
        public bool SkipCurrentStep(string sequenceId)
        {
            if (!_progress.TryGetValue(sequenceId, out var progress)) return false;
            if (progress.CurrentStepId == null) return false;
            if (!_sequences.TryGetValue(sequenceId, out var sequence)) return false;

            var step = sequence.GetStep(progress.CurrentStepId);
            if (step == null || !step.CanBeSkipped) return false;

            progress.SkippedSteps.Add(step.Id);
            progress.CurrentStepId = null;
            _progress[sequenceId] = progress;

            OnStepSkipped?.Invoke(sequence, step);
            ActivateNextStep(sequenceId);
            return true;
        }

        /// <summary>跳过整个序列</summary>
        public bool SkipSequence(string sequenceId)
        {
            if (!_progress.TryGetValue(sequenceId, out var progress)) return false;
            if (!_sequences.TryGetValue(sequenceId, out var sequence)) return false;

            foreach (var step in sequence.Steps)
            {
                if (!progress.IsStepCompleted(step.Id))
                    progress.SkippedSteps.Add(step.Id);
            }
            progress.SequenceCompleted = true;
            _progress[sequenceId] = progress;
            _completedSequences.Add(sequenceId);

            if (_activeSequenceId == sequenceId)
                _activeSequenceId = null;

            OnSequenceCompleted?.Invoke(sequence);
            return true;
        }

        // ---- 触发 ----

        /// <summary>通知玩家执行了动作</summary>
        public void NotifyActionPerformed(string actionId)
        {
            if (_allTutorialsDisabled) return;
            OnActionTriggered?.Invoke(actionId);
            CheckTriggers(TutorialTriggerType.ActionPerformed, actionId, null, null, 0f);
        }

        /// <summary>通知收集了物品</summary>
        public void NotifyItemCollected(string itemId)
        {
            if (_allTutorialsDisabled) return;
            OnItemTriggered?.Invoke(itemId);
            CheckTriggers(TutorialTriggerType.ItemCollected, null, itemId, null, 0f);
        }

        /// <summary>通知进入了房间</summary>
        public void NotifyRoomEntered(string roomId)
        {
            if (_allTutorialsDisabled) return;
            OnRoomTriggered?.Invoke(roomId);
            CheckTriggers(TutorialTriggerType.RoomEntered, null, null, roomId, 0f);
        }

        /// <summary>每帧更新</summary>
        public void Tick(float deltaTime)
        {
            if (_allTutorialsDisabled) return;

            float currentTime = _getTime();
            var toComplete = new List<string>();
            foreach (var kv in _progress)
            {
                if (kv.Value.CurrentStepId == null) continue;
                if (!_sequences.TryGetValue(kv.Key, out var sequence)) continue;

                var step = sequence.GetStep(kv.Value.CurrentStepId);
                if (step == null) continue;

                // 检查时间触发
                if (step.CompletionTrigger.Type == TutorialTriggerType.TimeElapsed)
                {
                    float elapsed = currentTime - kv.Value.StartTime;
                    if (elapsed >= step.CompletionTrigger.TimeSeconds)
                    {
                        toComplete.Add(kv.Key);
                    }
                }

                // 检查自动完成
                if (step.AutoCompleteTime > 0f)
                {
                    float stepElapsed = currentTime - kv.Value.StartTime;
                    if (stepElapsed >= step.AutoCompleteTime)
                    {
                        toComplete.Add(kv.Key);
                    }
                }
            }
            foreach (var seqId in toComplete)
                CompleteCurrentStep(seqId);
        }

        // ---- 查询 ----

        /// <summary>获取当前激活步骤</summary>
        public TutorialStep GetCurrentStep(string sequenceId)
        {
            if (!_progress.TryGetValue(sequenceId, out var progress)) return null;
            if (progress.CurrentStepId == null) return null;
            if (!_sequences.TryGetValue(sequenceId, out var sequence)) return null;
            return sequence.GetStep(progress.CurrentStepId);
        }

        /// <summary>获取步骤状态</summary>
        public TutorialStepState GetStepState(string sequenceId, string stepId)
        {
            if (!_progress.TryGetValue(sequenceId, out var progress))
                return TutorialStepState.Locked;

            if (progress.IsStepCompleted(stepId))
                return TutorialStepState.Completed;
            if (progress.IsStepSkipped(stepId))
                return TutorialStepState.Skipped;
            if (progress.CurrentStepId == stepId)
                return TutorialStepState.Active;

            return TutorialStepState.Locked;
        }

        /// <summary>序列是否已完成</summary>
        public bool IsSequenceCompleted(string sequenceId)
        {
            return _completedSequences.Contains(sequenceId);
        }

        /// <summary>获取进度百分比 0-1</summary>
        public float GetProgress(string sequenceId)
        {
            if (!_sequences.TryGetValue(sequenceId, out var sequence)) return 0f;
            if (!_progress.TryGetValue(sequenceId, out var progress)) return 0f;
            if (sequence.Steps.Count == 0) return 0f;

            int done = 0;
            foreach (var step in sequence.Steps)
            {
                if (progress.IsStepCompleted(step.Id) || progress.IsStepSkipped(step.Id))
                    done++;
            }
            return (float)done / sequence.Steps.Count;
        }

        /// <summary>获取所有注册序列</summary>
        public IReadOnlyDictionary<string, TutorialSequence> GetAllSequences() => _sequences;

        // ---- 内部 ----

        private void ActivateNextStep(string sequenceId)
        {
            if (!_progress.TryGetValue(sequenceId, out var progress)) return;
            if (!_sequences.TryGetValue(sequenceId, out var sequence)) return;

            foreach (var step in sequence.Steps)
            {
                if (progress.IsStepCompleted(step.Id) || progress.IsStepSkipped(step.Id))
                    continue;

                if (!ArePrerequisitesMet(step, progress))
                    continue;

                // 检查激活触发条件
                if (step.ActivationTrigger.Type == TutorialTriggerType.Immediate)
                {
                    progress.CurrentStepId = step.Id;
                    _progress[sequenceId] = progress;
                    OnStepActivated?.Invoke(sequence, step);
                    return;
                }
                // 非立即激活的步骤等待外部触发
            }

            // 没有更多可激活的步骤
            if (IsSequenceFullyCompleted(sequence, progress))
            {
                CompleteSequence(sequenceId);
            }
        }

        private bool ArePrerequisitesMet(TutorialStep step, TutorialProgress progress)
        {
            if (step.Prerequisites == null) return true;
            foreach (var prereq in step.Prerequisites)
            {
                if (!progress.IsStepCompleted(prereq))
                    return false;
            }
            return true;
        }

        private bool IsSequenceFullyCompleted(TutorialSequence sequence, TutorialProgress progress)
        {
            foreach (var step in sequence.Steps)
            {
                if (!step.IsOptional && !progress.IsStepCompleted(step.Id) && !progress.IsStepSkipped(step.Id))
                    return false;
            }
            return true;
        }

        private void CompleteSequence(string sequenceId)
        {
            if (!_progress.TryGetValue(sequenceId, out var progress)) return;
            if (!_sequences.TryGetValue(sequenceId, out var sequence)) return;

            progress.SequenceCompleted = true;
            _progress[sequenceId] = progress;
            _completedSequences.Add(sequenceId);

            if (_activeSequenceId == sequenceId)
                _activeSequenceId = null;

            OnSequenceCompleted?.Invoke(sequence);
        }

        private void CheckTriggers(TutorialTriggerType type, string actionId, string itemId, string roomId, float time)
        {
            var toComplete = new List<string>();
            foreach (var kv in _progress)
            {
                if (kv.Value.CurrentStepId == null) continue;
                if (!_sequences.TryGetValue(kv.Key, out var sequence)) continue;

                var step = sequence.GetStep(kv.Value.CurrentStepId);
                if (step == null) continue;

                bool triggered = step.CompletionTrigger.Type switch
                {
                    TutorialTriggerType.ActionPerformed => type == TutorialTriggerType.ActionPerformed
                        && step.CompletionTrigger.ActionId == actionId,
                    TutorialTriggerType.ItemCollected => type == TutorialTriggerType.ItemCollected
                        && step.CompletionTrigger.ItemId == itemId,
                    TutorialTriggerType.RoomEntered => type == TutorialTriggerType.RoomEntered
                        && step.CompletionTrigger.RoomId == roomId,
                    _ => false
                };

                if (triggered)
                {
                    toComplete.Add(kv.Key);
                }
            }
            foreach (var seqId in toComplete)
                CompleteCurrentStep(seqId);
        }
    }
}
