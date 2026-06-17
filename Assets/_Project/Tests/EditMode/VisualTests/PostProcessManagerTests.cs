// ============================================================================
// PostProcessManagerTests.cs — Last Metro Tests
// ============================================================================
// Tests for PostProcessManager: source registration, channel blending,
// dirty flag, and priority handling.
// ============================================================================

using System;
using NUnit.Framework;
using LastMetro.Visual;

namespace LastMetro.Tests.EditMode.VisualTests
{
    [TestFixture]
    public class PostProcessManagerTests
    {
        private PostProcessManager _manager;

        [SetUp]
        public void SetUp()
        {
            _manager = new PostProcessManager();
        }

        // ── Source registration ─────────────────────────────────────

        [Test]
        public void RegisterSource_AddsSource()
        {
            var source = new EffectSource("test");
            _manager.RegisterSource(source);
            Assert.AreEqual(1, _manager.SourceCount);
        }

        [Test]
        public void RegisterSource_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _manager.RegisterSource(null));
        }

        [Test]
        public void RegisterSource_Duplicate_Replaces()
        {
            var s1 = new EffectSource("test");
            s1.SetIntensity(PostProcessChannel.Vignette, 0.3f);
            _manager.RegisterSource(s1);

            var s2 = new EffectSource("test");
            s2.SetIntensity(PostProcessChannel.Vignette, 0.7f);
            _manager.RegisterSource(s2);

            Assert.AreEqual(1, _manager.SourceCount);
            Assert.AreEqual(0.7f, _manager.GetChannelIntensity(PostProcessChannel.Vignette), 0.01f);
        }

        [Test]
        public void UnregisterSource_RemovesSource()
        {
            _manager.RegisterSource(new EffectSource("test"));
            _manager.UnregisterSource("test");
            Assert.AreEqual(0, _manager.SourceCount);
        }

        [Test]
        public void UnregisterSource_NonExisting_NoError()
        {
            _manager.UnregisterSource("nonexistent");
            Assert.AreEqual(0, _manager.SourceCount);
        }

        [Test]
        public void GetSource_Existing_ReturnsSource()
        {
            var source = new EffectSource("test");
            _manager.RegisterSource(source);
            Assert.AreSame(source, _manager.GetSource("test"));
        }

        [Test]
        public void GetSource_NonExisting_ReturnsNull()
        {
            Assert.IsNull(_manager.GetSource("nonexistent"));
        }

        // ── Channel intensity ──────────────────────────────────────

        [Test]
        public void GetChannelIntensity_NoSources_ReturnsZero()
        {
            Assert.AreEqual(0f, _manager.GetChannelIntensity(PostProcessChannel.Vignette), 0.01f);
        }

        [Test]
        public void GetChannelIntensity_SingleSource_ReturnsValue()
        {
            var source = new EffectSource("test");
            source.SetIntensity(PostProcessChannel.Vignette, 0.5f);
            _manager.RegisterSource(source);

            Assert.AreEqual(0.5f, _manager.GetChannelIntensity(PostProcessChannel.Vignette), 0.01f);
        }

        [Test]
        public void GetChannelIntensity_MultipleSources_ReturnsMax()
        {
            var s1 = new EffectSource("low");
            s1.SetIntensity(PostProcessChannel.Bloom, 0.3f);
            _manager.RegisterSource(s1);

            var s2 = new EffectSource("high");
            s2.SetIntensity(PostProcessChannel.Bloom, 0.8f);
            _manager.RegisterSource(s2);

            Assert.AreEqual(0.8f, _manager.GetChannelIntensity(PostProcessChannel.Bloom), 0.01f);
        }

        [Test]
        public void GetChannelIntensity_DifferentChannels_Independent()
        {
            var source = new EffectSource("test");
            source.SetIntensity(PostProcessChannel.Vignette, 0.5f);
            source.SetIntensity(PostProcessChannel.Bloom, 0.8f);
            _manager.RegisterSource(source);

            Assert.AreEqual(0.5f, _manager.GetChannelIntensity(PostProcessChannel.Vignette), 0.01f);
            Assert.AreEqual(0.8f, _manager.GetChannelIntensity(PostProcessChannel.Bloom), 0.01f);
            Assert.AreEqual(0f, _manager.GetChannelIntensity(PostProcessChannel.MotionBlur), 0.01f);
        }

        // ── Dirty flag ─────────────────────────────────────────────

        [Test]
        public void IsDirty_TrueAfterRegister()
        {
            _manager.RegisterSource(new EffectSource("test"));
            Assert.IsTrue(_manager.IsDirty);
        }

        [Test]
        public void IsDirty_FalseAfterRecompute()
        {
            _manager.RegisterSource(new EffectSource("test"));
            _manager.GetChannelIntensity(PostProcessChannel.Vignette);
            Assert.IsFalse(_manager.IsDirty);
        }

        [Test]
        public void IsDirty_TrueAfterUnregister()
        {
            _manager.RegisterSource(new EffectSource("test"));
            _manager.GetChannelIntensity(PostProcessChannel.Vignette);
            _manager.UnregisterSource("test");
            Assert.IsTrue(_manager.IsDirty);
        }

        [Test]
        public void ClearDirty_ResetsFlag()
        {
            _manager.RegisterSource(new EffectSource("test"));
            _manager.ClearDirty();
            Assert.IsFalse(_manager.IsDirty);
        }

        // ── Clear ──────────────────────────────────────────────────

        [Test]
        public void Clear_RemovesAllSources()
        {
            _manager.RegisterSource(new EffectSource("a"));
            _manager.RegisterSource(new EffectSource("b"));
            _manager.Clear();
            Assert.AreEqual(0, _manager.SourceCount);
            Assert.AreEqual(0f, _manager.GetChannelIntensity(PostProcessChannel.Vignette), 0.01f);
        }

        // ── EffectSource ───────────────────────────────────────────

        [Test]
        public void EffectSource_SetIntensity_ClampsToRange()
        {
            var source = new EffectSource("test");
            source.SetIntensity(PostProcessChannel.Vignette, 1.5f);
            Assert.AreEqual(1f, source.GetIntensity(PostProcessChannel.Vignette), 0.01f);

            source.SetIntensity(PostProcessChannel.Bloom, -0.5f);
            Assert.AreEqual(0f, source.GetIntensity(PostProcessChannel.Bloom), 0.01f);
        }

        [Test]
        public void EffectSource_Reset_ClearsAllChannels()
        {
            var source = new EffectSource("test");
            source.SetIntensity(PostProcessChannel.Vignette, 0.5f);
            source.SetIntensity(PostProcessChannel.Bloom, 0.8f);
            source.Reset();

            Assert.AreEqual(0f, source.GetIntensity(PostProcessChannel.Vignette), 0.01f);
            Assert.AreEqual(0f, source.GetIntensity(PostProcessChannel.Bloom), 0.01f);
        }

        [Test]
        public void PostProcessChannel_Has11Values()
        {
            Assert.AreEqual(11, PostProcessChannelCount.Count);
        }

        // ── GetAllChannelIntensities ───────────────────────────────

        [Test]
        public void GetAllChannelIntensities_ReturnsAll11()
        {
            var source = new EffectSource("test");
            source.SetIntensity(PostProcessChannel.Vignette, 0.5f);
            _manager.RegisterSource(source);

            var all = _manager.GetAllChannelIntensities();
            Assert.AreEqual(11, all.Length);
            Assert.AreEqual(0.5f, all[(int)PostProcessChannel.Vignette], 0.01f);
        }
    }
}
