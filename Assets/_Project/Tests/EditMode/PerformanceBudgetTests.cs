// ============================================================================
// PerformanceBudgetTests — 性能预算测试
// ============================================================================

using NUnit.Framework;
using LastMetro.Core;

namespace LastMetro.Tests.EditMode
{
    [TestFixture]
    public sealed class PerformanceBudgetTests
    {
        private PerformanceBudget _budget;

        [SetUp]
        public void SetUp()
        {
            _budget = new PerformanceBudget();
            _budget.TargetFrameTimeMs = 16.67f;
        }

        [Test]
        public void SetBudget_StoresBudget()
        {
            _budget.SetBudget(PerfCategory.Rendering, 8f);
            Assert.AreEqual(8f, _budget.GetBudget(PerfCategory.Rendering).BudgetMs);
        }

        [Test]
        public void SetBudget_UpdatesTotal()
        {
            _budget.SetBudget(PerfCategory.Rendering, 8f);
            _budget.SetBudget(PerfCategory.Physics, 4f);
            Assert.AreEqual(12f, _budget.TotalBudgetMs, 0.01f);
        }

        [Test]
        public void SetBudget_Negative_ClampedToZero()
        {
            _budget.SetBudget(PerfCategory.Rendering, -5f);
            Assert.AreEqual(0f, _budget.GetBudget(PerfCategory.Rendering).BudgetMs);
        }

        [Test]
        public void UseDefaultBudgets_SetsAllCategories()
        {
            _budget.UseDefaultBudgets();
            Assert.IsTrue(_budget.TotalBudgetMs > 0);
            Assert.IsTrue(_budget.GetBudget(PerfCategory.Rendering).BudgetMs > 0);
            Assert.IsTrue(_budget.GetBudget(PerfCategory.Physics).BudgetMs > 0);
        }

        [Test]
        public void DistributeBudget_ProportionalAllocation()
        {
            var ratios = new System.Collections.Generic.Dictionary<PerfCategory, float>
            {
                { PerfCategory.Rendering, 0.5f },
                { PerfCategory.Physics, 0.5f }
            };
            _budget.DistributeBudget(ratios);
            var rendering = _budget.GetBudget(PerfCategory.Rendering);
            var physics = _budget.GetBudget(PerfCategory.Physics);
            Assert.AreEqual(rendering.BudgetMs, physics.BudgetMs, 0.01f);
        }

        [Test]
        public void SubmitTiming_RecordsUsage()
        {
            _budget.SetBudget(PerfCategory.Rendering, 8f);
            _budget.SubmitTiming(PerfCategory.Rendering, 5f);
            Assert.AreEqual(5f, _budget.GetBudget(PerfCategory.Rendering).UsedMs);
        }

        [Test]
        public void SubmitTiming_TracksPeak()
        {
            _budget.SetBudget(PerfCategory.Rendering, 8f);
            _budget.SubmitTiming(PerfCategory.Rendering, 5f);
            _budget.SubmitTiming(PerfCategory.Rendering, 3f);
            Assert.AreEqual(5f, _budget.GetBudget(PerfCategory.Rendering).PeakMs);
        }

        [Test]
        public void SubmitTiming_OverBudget_FiresEvent()
        {
            PerfCategory? exceededCategory = null;
            _budget.OnBudgetExceeded += (cat, _) => exceededCategory = cat;
            _budget.SetBudget(PerfCategory.Rendering, 8f);
            _budget.SubmitTiming(PerfCategory.Rendering, 10f);
            Assert.AreEqual(PerfCategory.Rendering, exceededCategory);
        }

        [Test]
        public void SubmitTiming_UnknownCategory_DoesNothing()
        {
            _budget.SubmitTiming(PerfCategory.Rendering, 5f); // no budget set
            Assert.AreEqual(0f, _budget.GetBudget(PerfCategory.Rendering).UsedMs);
        }

        [Test]
        public void EndFrame_ResetsUsedMs()
        {
            _budget.SetBudget(PerfCategory.Rendering, 8f);
            _budget.SubmitTiming(PerfCategory.Rendering, 5f);
            _budget.EndFrame();
            Assert.AreEqual(0f, _budget.GetBudget(PerfCategory.Rendering).UsedMs);
        }

        [Test]
        public void EndFrame_OverBudget_IncrementsCounter()
        {
            _budget.SetOverBudgetThreshold(1);
            _budget.SetBudget(PerfCategory.Rendering, 8f);
            _budget.SubmitTiming(PerfCategory.Rendering, 20f);
            _budget.EndFrame();
            Assert.AreEqual(1, _budget.OverBudgetFrames);
        }

        [Test]
        public void EndFrame_UnderBudget_DecrementsCounter()
        {
            _budget.SetBudget(PerfCategory.Rendering, 8f);
            _budget.SubmitTiming(PerfCategory.Rendering, 20f);
            _budget.EndFrame();
            _budget.SubmitTiming(PerfCategory.Rendering, 2f);
            _budget.EndFrame();
            Assert.AreEqual(0, _budget.OverBudgetFrames);
        }

        [Test]
        public void OverBudgetThreshold_TriggersSuggestion()
        {
            _budget.SetOverBudgetThreshold(2);
            _budget.SetBudget(PerfCategory.Rendering, 8f);

            _budget.SubmitTiming(PerfCategory.Rendering, 20f);
            _budget.EndFrame();
            _budget.SubmitTiming(PerfCategory.Rendering, 20f);
            _budget.EndFrame();

            Assert.IsTrue(_budget.GetSuggestions().Count > 0);
        }

        [Test]
        public void GetTotalUsedMs_SumsAll()
        {
            _budget.SetBudget(PerfCategory.Rendering, 8f);
            _budget.SetBudget(PerfCategory.Physics, 4f);
            _budget.SubmitTiming(PerfCategory.Rendering, 5f);
            _budget.SubmitTiming(PerfCategory.Physics, 3f);
            Assert.AreEqual(8f, _budget.GetTotalUsedMs(), 0.01f);
        }

        [Test]
        public void GetMostStressedCategory_ReturnsHighestRatio()
        {
            _budget.SetBudget(PerfCategory.Rendering, 10f);
            _budget.SetBudget(PerfCategory.Physics, 10f);
            _budget.SubmitTiming(PerfCategory.Rendering, 9f); // 90%
            _budget.SubmitTiming(PerfCategory.Physics, 5f);   // 50%
            Assert.AreEqual(PerfCategory.Rendering, _budget.GetMostStressedCategory());
        }

        [Test]
        public void GetMostStressedCategory_NoBudgets_ReturnsNull()
        {
            Assert.IsNull(_budget.GetMostStressedCategory());
        }

        [Test]
        public void ResetPeaks_ClearsPeakData()
        {
            _budget.SetBudget(PerfCategory.Rendering, 8f);
            _budget.SubmitTiming(PerfCategory.Rendering, 7f);
            _budget.ResetPeaks();
            Assert.AreEqual(0f, _budget.GetBudget(PerfCategory.Rendering).PeakMs);
        }

        [Test]
        public void CategoryBudget_IsOverBudget()
        {
            _budget.SetBudget(PerfCategory.Rendering, 8f);
            _budget.SubmitTiming(PerfCategory.Rendering, 10f);
            Assert.IsTrue(_budget.GetBudget(PerfCategory.Rendering).IsOverBudget);
        }

        [Test]
        public void CategoryBudget_UsageRatio()
        {
            _budget.SetBudget(PerfCategory.Rendering, 10f);
            _budget.SubmitTiming(PerfCategory.Rendering, 5f);
            Assert.AreEqual(0.5f, _budget.GetBudget(PerfCategory.Rendering).UsageRatio, 0.01f);
        }

        [Test]
        public void OnDegradationSuggested_Fires()
        {
            DegradationSuggestion? received = null;
            _budget.OnDegradationSuggested += s => received = s;
            _budget.SetOverBudgetThreshold(1);
            _budget.SetBudget(PerfCategory.Rendering, 8f);
            _budget.SubmitTiming(PerfCategory.Rendering, 20f);
            _budget.EndFrame();
            Assert.IsNotNull(received);
        }

        [Test]
        public void GetAllBudgets_ReturnsAllSet()
        {
            _budget.SetBudget(PerfCategory.Rendering, 8f);
            _budget.SetBudget(PerfCategory.Physics, 4f);
            Assert.AreEqual(2, _budget.GetAllBudgets().Count);
        }

        [Test]
        public void TargetFrameTimeMs_ClampedToMinimum()
        {
            _budget.TargetFrameTimeMs = 0.5f;
            Assert.AreEqual(1f, _budget.TargetFrameTimeMs);
        }
    }
}
