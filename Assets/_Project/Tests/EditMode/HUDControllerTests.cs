// ============================================================================
// HUDControllerTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for HUDController data binding and dirty flag.
// Run via Unity Test Runner (EditMode).
// ============================================================================

using NUnit.Framework;
using LastMetro.UI;
using LastMetro.Events;
using LastMetro.Foundation;

namespace LastMetro.Tests
{
    [TestFixture]
    public class HUDControllerTests
    {
        private HUDController _hud;

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
            _hud = new HUDController();
        }

        // ----------------------------------------------------------------
        // TC-01: Initial data is default
        // ----------------------------------------------------------------

        [Test]
        public void InitialData_IsDefault()
        {
            Assert.AreEqual(100f, _hud.Data.SanityCurrent);
            Assert.AreEqual(0, _hud.Data.Score);
            Assert.AreEqual(0, _hud.Data.FloorIndex);
            Assert.IsFalse(_hud.Data.AnomalyHintVisible);
        }

        // ----------------------------------------------------------------
        // TC-02: SetSanity updates data
        // ----------------------------------------------------------------

        [Test]
        public void SetSanity_UpdatesData()
        {
            _hud.SetSanity(50f, 100f, "恐慌");
            Assert.AreEqual(50f, _hud.Data.SanityCurrent);
            Assert.AreEqual("恐慌", _hud.Data.SanityTier);
        }

        // ----------------------------------------------------------------
        // TC-03: SetSanity marks dirty
        // ----------------------------------------------------------------

        [Test]
        public void SetSanity_MarksDirty()
        {
            _hud.SetSanity(50f, 100f, "恐慌");
            Assert.IsTrue(_hud.IsDirty);
            Assert.That(_hud.DirtyFields, Does.Contain("sanity"));
        }

        // ----------------------------------------------------------------
        // TC-04: Same value doesn't mark dirty
        // ----------------------------------------------------------------

        [Test]
        public void SetSanity_SameValue_NotDirty()
        {
            _hud.ClearDirty();
            _hud.SetSanity(100f, 100f, "正常"); // same as default
            Assert.IsFalse(_hud.IsDirty);
        }

        // ----------------------------------------------------------------
        // TC-05: SanityNormalized
        // ----------------------------------------------------------------

        [Test]
        public void SanityNormalized_CalculatesCorrectly()
        {
            _hud.SetSanity(50f, 100f, "恐慌");
            Assert.AreEqual(0.5f, _hud.SanityNormalized, 0.01f);
        }

        [Test]
        public void SanityNormalized_ZeroMax_ReturnsZero()
        {
            _hud.SetSanity(0f, 0f, "正常");
            Assert.AreEqual(0f, _hud.SanityNormalized);
        }

        // ----------------------------------------------------------------
        // TC-06: SetScore
        // ----------------------------------------------------------------

        [Test]
        public void SetScore_UpdatesAndMarksDirty()
        {
            _hud.SetScore(500);
            Assert.AreEqual(500, _hud.Data.Score);
            Assert.IsTrue(_hud.IsDirty);
            Assert.That(_hud.DirtyFields, Does.Contain("score"));
        }

        // ----------------------------------------------------------------
        // TC-07: SetFloor
        // ----------------------------------------------------------------

        [Test]
        public void SetFloor_UpdatesAndMarksDirty()
        {
            _hud.SetFloor(3, "B4");
            Assert.AreEqual(3, _hud.Data.FloorIndex);
            Assert.AreEqual("B4", _hud.Data.FloorName);
            Assert.That(_hud.DirtyFields, Does.Contain("floor"));
        }

        // ----------------------------------------------------------------
        // TC-08: Anomaly hint show/hide
        // ----------------------------------------------------------------

        [Test]
        public void AnomalyHint_ShowHide()
        {
            _hud.ShowAnomalyHint("灯光闪烁异常");
            Assert.IsTrue(_hud.Data.AnomalyHintVisible);
            Assert.AreEqual("灯光闪烁异常", _hud.Data.AnomalyHintText);
            Assert.That(_hud.DirtyFields, Does.Contain("anomaly_hint"));

            _hud.ClearDirty();
            _hud.HideAnomalyHint();
            Assert.IsFalse(_hud.Data.AnomalyHintVisible);
            Assert.That(_hud.DirtyFields, Does.Contain("anomaly_hint"));
        }

        // ----------------------------------------------------------------
        // TC-09: Entity warning show/hide
        // ----------------------------------------------------------------

        [Test]
        public void EntityWarning_ShowHide()
        {
            _hud.ShowEntityWarning("注视者接近中");
            Assert.IsTrue(_hud.Data.EntityWarningVisible);
            Assert.AreEqual("注视者接近中", _hud.Data.EntityWarningText);

            _hud.ClearDirty();
            _hud.HideEntityWarning();
            Assert.IsFalse(_hud.Data.EntityWarningVisible);
        }

        // ----------------------------------------------------------------
        // TC-10: HideAnomalyHint when already hidden — no dirty
        // ----------------------------------------------------------------

        [Test]
        public void HideAnomalyHint_AlreadyHidden_NotDirty()
        {
            _hud.ClearDirty();
            _hud.HideAnomalyHint(); // already hidden by default
            Assert.IsFalse(_hud.IsDirty);
        }

        // ----------------------------------------------------------------
        // TC-11: SetElapsedTime
        // ----------------------------------------------------------------

        [Test]
        public void SetElapsedTime_UpdatesAndMarksDirty()
        {
            _hud.SetElapsedTime(123.5f);
            Assert.AreEqual(123.5f, _hud.Data.ElapsedTime, 0.1f);
            Assert.That(_hud.DirtyFields, Does.Contain("timer"));
        }

        // ----------------------------------------------------------------
        // TC-12: Puzzle progress show/hide
        // ----------------------------------------------------------------

        [Test]
        public void PuzzleProgress_ShowHide()
        {
            _hud.ShowPuzzleProgress(0.75f);
            Assert.IsTrue(_hud.Data.PuzzleProgressVisible);
            Assert.AreEqual(0.75f, _hud.Data.PuzzleProgress, 0.01f);

            _hud.ClearDirty();
            _hud.HidePuzzleProgress();
            Assert.IsFalse(_hud.Data.PuzzleProgressVisible);
        }

        // ----------------------------------------------------------------
        // TC-13: SetPlayerCount
        // ----------------------------------------------------------------

        [Test]
        public void SetPlayerCount_UpdatesAndMarksDirty()
        {
            _hud.SetPlayerCount(4, 3);
            Assert.AreEqual(4, _hud.Data.PlayerCount);
            Assert.AreEqual(3, _hud.Data.AlivePlayerCount);
            Assert.That(_hud.DirtyFields, Does.Contain("players"));
        }

        // ----------------------------------------------------------------
        // TC-14: ClearDirty resets flag
        // ----------------------------------------------------------------

        [Test]
        public void ClearDirty_ResetsFlag()
        {
            _hud.SetScore(100);
            Assert.IsTrue(_hud.IsDirty);

            _hud.ClearDirty();
            Assert.IsFalse(_hud.IsDirty);
            Assert.AreEqual(0, _hud.DirtyFields.Count);
        }

        // ----------------------------------------------------------------
        // TC-15: Reset clears everything
        // ----------------------------------------------------------------

        [Test]
        public void Reset_ClearsAll()
        {
            _hud.SetSanity(50f, 100f, "恐慌");
            _hud.SetScore(999);
            _hud.ShowEntityWarning("test");

            _hud.Reset();

            Assert.AreEqual(100f, _hud.Data.SanityCurrent);
            Assert.AreEqual(0, _hud.Data.Score);
            Assert.IsFalse(_hud.Data.EntityWarningVisible);
            Assert.IsTrue(_hud.IsDirty);
        }

        // ----------------------------------------------------------------
        // TC-16: SetSanity publishes event
        // ----------------------------------------------------------------

        [Test]
        public void SetSanity_PublishesEvent()
        {
            HUDUpdatedEvent received = default;
            EventBus.Subscribe<HUDUpdatedEvent>(evt => received = evt);

            _hud.SetSanity(50f, 100f, "恐慌");

            Assert.AreEqual("sanity", received.ChangedField);
            Assert.AreSame(_hud.Data, received.Data);
        }

        // ----------------------------------------------------------------
        // TC-17: Multiple dirty fields accumulate
        // ----------------------------------------------------------------

        [Test]
        public void MultipleChanges_AccumulateDirtyFields()
        {
            _hud.SetScore(100);
            _hud.SetFloor(1, "B2");
            _hud.ShowAnomalyHint("test");

            Assert.AreEqual(3, _hud.DirtyFields.Count);
            Assert.That(_hud.DirtyFields, Does.Contain("score"));
            Assert.That(_hud.DirtyFields, Does.Contain("floor"));
            Assert.That(_hud.DirtyFields, Does.Contain("anomaly_hint"));
        }
    }
}
