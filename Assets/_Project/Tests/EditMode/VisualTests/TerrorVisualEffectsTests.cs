// ============================================================================
// TerrorVisualEffectsTests.cs — Last Metro Tests
// ============================================================================
// Tests for TerrorVisualEffects: terror-to-visual mapping.
// ============================================================================

using NUnit.Framework;
using LastMetro.Visual;

namespace LastMetro.Tests.EditMode.VisualTests
{
    [TestFixture]
    public class TerrorVisualEffectsTests
    {
        private PostProcessManager _postProcess;
        private TerrorVisualEffects _terror;

        [SetUp]
        public void SetUp()
        {
            _postProcess = new PostProcessManager();
            _terror = new TerrorVisualEffects(_postProcess);
        }

        [Test]
        public void InitialTerrorLevel_IsZero()
        {
            Assert.AreEqual(0f, _terror.TerrorLevel, 0.01f);
        }

        [Test]
        public void SetTerrorLevel_UpdatesLevel()
        {
            _terror.SetTerrorLevel(50f);
            Assert.AreEqual(50f, _terror.TerrorLevel, 0.01f);
        }

        [Test]
        public void SetTerrorLevel_ClampsToRange()
        {
            _terror.SetTerrorLevel(150f);
            Assert.AreEqual(100f, _terror.TerrorLevel, 0.01f);

            _terror.SetTerrorLevel(-10f);
            Assert.AreEqual(0f, _terror.TerrorLevel, 0.01f);
        }

        [Test]
        public void SetTerrorLevel_IncreasesVignette()
        {
            _terror.SetTerrorLevel(50f);
            float vignette = _postProcess.GetChannelIntensity(PostProcessChannel.Vignette);
            Assert.Greater(vignette, 0f);
        }

        [Test]
        public void SetTerrorLevel_IncreasesChromaticAberration()
        {
            _terror.SetTerrorLevel(75f);
            float ca = _postProcess.GetChannelIntensity(PostProcessChannel.ChromaticAberration);
            Assert.Greater(ca, 0f);
        }

        [Test]
        public void SetTerrorLevel_High_MoreEffects()
        {
            _terror.SetTerrorLevel(25f);
            float low = _postProcess.GetChannelIntensity(PostProcessChannel.Vignette);

            _terror.SetTerrorLevel(75f);
            float high = _postProcess.GetChannelIntensity(PostProcessChannel.Vignette);

            Assert.Greater(high, low);
        }

        [Test]
        public void Reset_ClearsAllEffects()
        {
            _terror.SetTerrorLevel(80f);
            _terror.Reset();

            Assert.AreEqual(0f, _terror.TerrorLevel, 0.01f);
            Assert.AreEqual(0f, _postProcess.GetChannelIntensity(PostProcessChannel.Vignette), 0.01f);
        }

        [Test]
        public void TerrorVisualEffects_RegistersSource()
        {
            Assert.AreEqual(1, _postProcess.SourceCount);
        }

        [Test]
        public void TerrorVisualEffects_SourceId_IsTerror()
        {
            var source = _postProcess.GetSource(TerrorVisualEffects.SourceId);
            Assert.IsNotNull(source);
            Assert.AreEqual(TerrorVisualEffects.Priority, source.Priority);
        }
    }
}
