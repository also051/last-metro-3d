// ============================================================================
// PerformanceBudget — 性能预算管理
// 各系统帧时间预算分配、超支检测、降级策略
// ============================================================================

using System;
using System.Collections.Generic;

namespace LastMetro.Core
{
    /// <summary>性能系统类别</summary>
    public enum PerfCategory
    {
        Rendering,
        Physics,
        AI,
        Audio,
        Network,
        UI,
        Scripting,
        Other
    }

    /// <summary>系统预算</summary>
    public struct CategoryBudget
    {
        public PerfCategory Category;
        public float BudgetMs;       // 帧时间预算（毫秒）
        public float UsedMs;         // 实际使用
        public float PeakMs;         // 峰值使用

        public float UsageRatio => BudgetMs > 0f ? UsedMs / BudgetMs : 0f;
        public bool IsOverBudget => UsedMs > BudgetMs;

        public CategoryBudget(PerfCategory category, float budgetMs)
        {
            Category = category;
            BudgetMs = budgetMs;
            UsedMs = 0f;
            PeakMs = 0f;
        }
    }

    /// <summary>降级策略</summary>
    public enum DegradationAction
    {
        None,
        ReduceParticleCount,
        ReduceDrawDistance,
        DisableShadows,
        ReduceTextureQuality,
        DisablePostProcessing,
        ReduceAIUpdateRate,
        DisableAmbientOcclusion
    }

    /// <summary>降级建议</summary>
    public struct DegradationSuggestion
    {
        public PerfCategory Category;
        public DegradationAction Action;
        public float ExpectedSavingMs;
        public string Reason;
    }

    /// <summary>性能预算管理器</summary>
    public sealed class PerformanceBudget
    {
        private readonly Dictionary<PerfCategory, CategoryBudget> _budgets = new Dictionary<PerfCategory, CategoryBudget>();
        private readonly List<DegradationSuggestion> _suggestions = new List<DegradationSuggestion>();
        private float _targetFrameTimeMs = 16.67f; // 60 FPS
        private float _totalBudgetMs;
        private int _overBudgetFrames;
        private int _overBudgetThreshold = 30; // 连续N帧超支才触发降级

        public event Action<PerfCategory, float> OnBudgetExceeded;
        public event Action<DegradationSuggestion> OnDegradationSuggested;

        public float TargetFrameTimeMs
        {
            get => _targetFrameTimeMs;
            set => _targetFrameTimeMs = Math.Max(1f, value);
        }

        public float TotalBudgetMs => _totalBudgetMs;
        public int OverBudgetFrames => _overBudgetFrames;

        // ---- 配置 ----

        /// <summary>设置类别预算</summary>
        public void SetBudget(PerfCategory category, float budgetMs)
        {
            _budgets[category] = new CategoryBudget(category, Math.Max(0f, budgetMs));
            RecalculateTotal();
        }

        /// <summary>按比例分配预算（基于目标帧时间）</summary>
        public void DistributeBudget(Dictionary<PerfCategory, float> ratios)
        {
            float totalRatio = 0f;
            foreach (var kv in ratios)
                totalRatio += kv.Value;

            foreach (var kv in ratios)
            {
                float budget = _targetFrameTimeMs * (kv.Value / totalRatio);
                _budgets[kv.Key] = new CategoryBudget(kv.Key, budget);
            }
            RecalculateTotal();
        }

        /// <summary>使用默认预算分配</summary>
        public void UseDefaultBudgets()
        {
            SetBudget(PerfCategory.Rendering, _targetFrameTimeMs * 0.40f);
            SetBudget(PerfCategory.Physics, _targetFrameTimeMs * 0.15f);
            SetBudget(PerfCategory.AI, _targetFrameTimeMs * 0.15f);
            SetBudget(PerfCategory.Audio, _targetFrameTimeMs * 0.05f);
            SetBudget(PerfCategory.Network, _targetFrameTimeMs * 0.05f);
            SetBudget(PerfCategory.UI, _targetFrameTimeMs * 0.10f);
            SetBudget(PerfCategory.Scripting, _targetFrameTimeMs * 0.08f);
            SetBudget(PerfCategory.Other, _targetFrameTimeMs * 0.02f);
        }

        /// <summary>设置超支检测阈值</summary>
        public void SetOverBudgetThreshold(int frames)
        {
            _overBudgetThreshold = Math.Max(1, frames);
        }

        // ---- 数据输入 ----

        /// <summary>提交类别帧时间</summary>
        public void SubmitTiming(PerfCategory category, float usedMs)
        {
            if (!_budgets.TryGetValue(category, out var budget)) return;

            budget.UsedMs = usedMs;
            if (usedMs > budget.PeakMs)
                budget.PeakMs = usedMs;
            _budgets[category] = budget;

            if (budget.IsOverBudget)
            {
                OnBudgetExceeded?.Invoke(category, usedMs - budget.BudgetMs);
            }
        }

        /// <summary>帧结束，检查总体预算</summary>
        public void EndFrame()
        {
            float totalUsed = 0f;
            foreach (var kv in _budgets)
                totalUsed += kv.Value.UsedMs;

            if (totalUsed > _targetFrameTimeMs)
            {
                _overBudgetFrames++;
                if (_overBudgetFrames >= _overBudgetThreshold)
                {
                    GenerateDegradationSuggestions();
                }
            }
            else
            {
                _overBudgetFrames = Math.Max(0, _overBudgetFrames - 1);
            }

            // 重置本帧使用量
            var keys = new List<PerfCategory>(_budgets.Keys);
            foreach (var key in keys)
            {
                var b = _budgets[key];
                b.UsedMs = 0f;
                _budgets[key] = b;
            }
        }

        // ---- 查询 ----

        /// <summary>获取类别预算</summary>
        public CategoryBudget GetBudget(PerfCategory category)
        {
            return _budgets.TryGetValue(category, out var b) ? b : default;
        }

        /// <summary>获取所有预算</summary>
        public IReadOnlyDictionary<PerfCategory, CategoryBudget> GetAllBudgets() => _budgets;

        /// <summary>获取总使用量</summary>
        public float GetTotalUsedMs()
        {
            float total = 0f;
            foreach (var kv in _budgets)
                total += kv.Value.UsedMs;
            return total;
        }

        /// <summary>获取预算使用率最高的类别</summary>
        public PerfCategory? GetMostStressedCategory()
        {
            PerfCategory? worst = null;
            float highestRatio = 0f;

            foreach (var kv in _budgets)
            {
                if (kv.Value.UsageRatio > highestRatio)
                {
                    highestRatio = kv.Value.UsageRatio;
                    worst = kv.Key;
                }
            }

            return worst;
        }

        /// <summary>获取降级建议</summary>
        public IReadOnlyList<DegradationSuggestion> GetSuggestions() => _suggestions;

        /// <summary>清除峰值数据</summary>
        public void ResetPeaks()
        {
            var keys = new List<PerfCategory>(_budgets.Keys);
            foreach (var key in keys)
            {
                var b = _budgets[key];
                b.PeakMs = 0f;
                _budgets[key] = b;
            }
            _overBudgetFrames = 0;
        }

        // ---- 内部 ----

        private void RecalculateTotal()
        {
            _totalBudgetMs = 0f;
            foreach (var kv in _budgets)
                _totalBudgetMs += kv.Value.BudgetMs;
        }

        private void GenerateDegradationSuggestions()
        {
            _suggestions.Clear();

            // 按使用率排序，超支最多的优先
            var sorted = new List<CategoryBudget>(_budgets.Values);
            sorted.Sort((a, b) => b.UsageRatio.CompareTo(a.UsageRatio));

            foreach (var budget in sorted)
            {
                if (!budget.IsOverBudget) continue;

                var action = SuggestAction(budget.Category);
                if (action != DegradationAction.None)
                {
                    _suggestions.Add(new DegradationSuggestion
                    {
                        Category = budget.Category,
                        Action = action,
                        ExpectedSavingMs = budget.UsedMs - budget.BudgetMs,
                        Reason = $"{budget.Category}超支{budget.UsedMs - budget.BudgetMs:F1}ms"
                    });
                    OnDegradationSuggested?.Invoke(_suggestions[_suggestions.Count - 1]);
                }
            }
        }

        private DegradationAction SuggestAction(PerfCategory category)
        {
            return category switch
            {
                PerfCategory.Rendering => DegradationAction.ReduceDrawDistance,
                PerfCategory.Physics => DegradationAction.None,
                PerfCategory.AI => DegradationAction.ReduceAIUpdateRate,
                PerfCategory.Audio => DegradationAction.None,
                PerfCategory.UI => DegradationAction.None,
                _ => DegradationAction.None
            };
        }
    }
}
