// ============================================================================
// TutorialProgressTracker — 教程进度持久化
// 导出/导入进度数据，供存档系统使用
// ============================================================================

using System;
using System.Collections.Generic;

namespace LastMetro.UI
{
    /// <summary>可序列化的教程进度数据</summary>
    [Serializable]
    public struct TutorialSaveData
    {
        public List<string> CompletedSequenceIds;
        public List<TutorialStepSave> StepSaves;

        [Serializable]
        public struct TutorialStepSave
        {
            public string SequenceId;
            public string StepId;
            public bool Completed;
            public bool Skipped;
        }
    }

    /// <summary>教程进度追踪器</summary>
    public sealed class TutorialProgressTracker
    {
        private readonly TutorialManager _manager;
        private readonly HintSystem _hintSystem;
        private readonly Dictionary<string, TutorialSaveData> _slotData = new Dictionary<string, TutorialSaveData>();

        public event Action<string> OnSlotSaved;
        public event Action<string> OnSlotLoaded;

        public TutorialProgressTracker(TutorialManager manager, HintSystem hintSystem)
        {
            _manager = manager ?? throw new ArgumentNullException(nameof(manager));
            _hintSystem = hintSystem ?? throw new ArgumentNullException(nameof(hintSystem));
        }

        /// <summary>导出当前进度为可保存数据</summary>
        public TutorialSaveData ExportProgress()
        {
            var data = new TutorialSaveData
            {
                CompletedSequenceIds = new List<string>(_manager.CompletedSequences),
                StepSaves = new List<TutorialSaveData.TutorialStepSave>()
            };

            foreach (var sequence in _manager.GetAllSequences().Values)
            {
                foreach (var step in sequence.Steps)
                {
                    var state = _manager.GetStepState(sequence.Id, step.Id);
                    if (state == TutorialStepState.Completed || state == TutorialStepState.Skipped)
                    {
                        data.StepSaves.Add(new TutorialSaveData.TutorialStepSave
                        {
                            SequenceId = sequence.Id,
                            StepId = step.Id,
                            Completed = state == TutorialStepState.Completed,
                            Skipped = state == TutorialStepState.Skipped
                        });
                    }
                }
            }

            return data;
        }

        /// <summary>从保存数据恢复进度</summary>
        public void ImportProgress(TutorialSaveData data)
        {
            if (data.CompletedSequenceIds != null)
            {
                foreach (var id in data.CompletedSequenceIds)
                {
                    if (_manager.GetAllSequences().ContainsKey(id))
                    {
                        // 标记为已完成
                        _manager.StartSequence(id);
                        _manager.SkipSequence(id);
                    }
                }
            }
        }

        /// <summary>保存到指定槽位</summary>
        public void SaveToSlot(string slotId)
        {
            _slotData[slotId] = ExportProgress();
            OnSlotSaved?.Invoke(slotId);
        }

        /// <summary>从指定槽位加载</summary>
        public bool LoadFromSlot(string slotId)
        {
            if (!_slotData.TryGetValue(slotId, out var data)) return false;
            ImportProgress(data);
            OnSlotLoaded?.Invoke(slotId);
            return true;
        }

        /// <summary>检查槽位是否存在</summary>
        public bool HasSlot(string slotId)
        {
            return _slotData.ContainsKey(slotId);
        }

        /// <summary>删除槽位</summary>
        public bool DeleteSlot(string slotId)
        {
            return _slotData.Remove(slotId);
        }

        /// <summary>清除所有槽位</summary>
        public void ClearAllSlots()
        {
            _slotData.Clear();
        }

        /// <summary>获取完成统计</summary>
        public (int completed, int total, float ratio) GetCompletionStats()
        {
            var allSequences = _manager.GetAllSequences();
            int total = allSequences.Count;
            int completed = 0;

            foreach (var seq in allSequences.Values)
            {
                if (_manager.IsSequenceCompleted(seq.Id))
                    completed++;
            }

            float ratio = total > 0 ? (float)completed / total : 0f;
            return (completed, total, ratio);
        }

        /// <summary>获取序列完成统计</summary>
        public (int completedSteps, int totalSteps, float ratio) GetSequenceStats(string sequenceId)
        {
            var sequences = _manager.GetAllSequences();
            if (!sequences.TryGetValue(sequenceId, out var sequence))
                return (0, 0, 0f);

            int total = sequence.Steps.Count;
            int completed = 0;
            foreach (var step in sequence.Steps)
            {
                var state = _manager.GetStepState(sequenceId, step.Id);
                if (state == TutorialStepState.Completed || state == TutorialStepState.Skipped)
                    completed++;
            }

            float ratio = total > 0 ? (float)completed / total : 0f;
            return (completed, total, ratio);
        }
    }
}
