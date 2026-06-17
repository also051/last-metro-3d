// ============================================================================
// ScreenEffectsTests.cs — Last Metro Tests
// ============================================================================
// Tests for ScreenEffects: flash, fade, shake, color overlay.
// ============================================================================

using NUnit.Framework;
using LastMetro.Visual;

namespace LastMetro.Tests.EditMode.VisualTests
{
    [TestFixture]
    public class ScreenEffectsTests
    {
        private ScreenEffects _effects;
        private float _mockTime;

        [SetUp]
        public void SetUp()
        {
            _mockTime = 100f;
            _effects = new ScreenEffects(() => _mockTime);
        }

        // ── Initial state ────────────────────────────────────────────

        [Test]
        public void InitialState_NoActiveEffect()
        {
            Assert.IsFalse(_effects.HasActiveEffect);
            Assert.AreEqual(ScreenEffectType.None, _effects.CurrentEffect.Type);
        }

        // ── Flash ────────────────────────────────────────────────────

        [Test]
        public void Flash_SetsActiveEffect()
        {
            _effects.Flash();
            Assert.IsTrue(_effects.HasActiveEffect);
            Assert.AreEqual(ScreenEffectType.Flash, _effects.CurrentEffect.Type);
        }

        [Test]
        public void Flash_Intensity_Clamped()
        {
            _effects.Flash(2f);
            Assert.AreEqual(1f, _effects.CurrentEffect.Intensity, 0.01f);
        }

        // ── Fade ─────────────────────────────────────────────────────

        [Test]
        public void Fade_SetsActiveEffect()
        {
            _effects.Fade();
            Assert.IsTrue(_effects.HasActiveEffect);
            Assert.AreEqual(ScreenEffectType.Fade, _effects.CurrentEffect.Type);
        }

        // ── Shake ────────────────────────────────────────────────────

        [Test]
        public void Shake_SetsActiveEffect()
        {
            _effects.Shake();
            Assert.IsTrue(_effects.HasActiveEffect);
            Assert.AreEqual(ScreenEffectType.Shake, _effects.CurrentEffect.Type);
        }

        // ── ColorOverlay ─────────────────────────────────────────────

        [Test]
        public void ColorOverlay_SetsActiveEffect()
        {
            _effects.ColorOverlay();
            Assert.IsTrue(_effects.HasActiveEffect);
            Assert.AreEqual(ScreenEffectType.ColorOverlay, _effects.CurrentEffect.Type);
        }

        // ── Update ───────────────────────────────────────────────────

        [Test]
        public void Update_ProgressesEffect()
        {
            _effects.Flash(1f, 1f);
            _effects.Update(0.5f);
            Assert.AreEqual(0.5f, _effects.CurrentEffect.Progress, 0.01f);
        }

        [Test]
        public void Update_CompletesEffect()
        {
            _effects.Flash(1f, 1f);
            _effects.Update(1.5f);
            Assert.IsFalse(_effects.HasActiveEffect);
        }

        [Test]
        public void Update_NoEffect_DoesNotCrash()
        {
            _effects.Update(0.016f);
            Assert.IsFalse(_effects.HasActiveEffect);
        }

        // ── Cancel ───────────────────────────────────────────────────

        [Test]
        public void Cancel_StopsEffect()
        {
            _effects.Flash();
            _effects.Cancel();
            Assert.IsFalse(_effects.HasActiveEffect);
        }

        [Test]
        public void Cancel_NoEffect_DoesNotCrash()
        {
            _effects.Cancel();
            Assert.IsFalse(_effects.HasActiveEffect);
        }

        // ── GetCurrentIntensity ──────────────────────────────────────

        [Test]
        public void GetCurrentIntensity_NoEffect_ReturnsZero()
        {
            Assert.AreEqual(0f, _effects.GetCurrentIntensity(), 0.01f);
        }

        [Test]
        public void GetCurrentIntensity_WithEffect_ReturnsNonZero()
        {
            _effects.Flash(1f, 1f);
            float intensity = _effects.GetCurrentIntensity();
            Assert.Greater(intensity, 0f);
        }

        [Test]
        public void GetCurrentIntensity_FadesOverTime()
        {
            _effects.Flash(1f, 1f);
            float start = _effects.GetCurrentIntensity();

            _effects.Update(0.5f);
            float mid = _effects.GetCurrentIntensity();

            Assert.Greater(start, mid);
        }

        // ── ScreenEffectState ────────────────────────────────────────

        [Test]
        public void ScreenEffectState_Progress_CalculatesCorrectly()
        {
            var state = new ScreenEffectState
            {
                Duration = 2f,
                Elapsed = 1f
            };
            Assert.AreEqual(0.5f, state.Progress, 0.01f);
        }

        [Test]
        public void ScreenEffectState_Remaining_CalculatesCorrectly()
        {
            var state = new ScreenEffectState
            {
                Duration = 2f,
                Elapsed = 0.5f
            };
            Assert.AreEqual(1.5f, state.Remaining, 0.01f);
        }
    }
}
