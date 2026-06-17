// ============================================================================
// StationVisualIntegrationTests.cs — Last Metro Tests
// ============================================================================
// Tests for PostProcessManager + TerrorVisualEffects + ScreenEffects integration
// into StationRuntime.
// ============================================================================

using System.Collections.Generic;
using LastMetro.Audio;
using LastMetro.Core;
using LastMetro.Foundation;
using LastMetro.Station;
using LastMetro.Visual;
using NUnit.Framework;

namespace LastMetro.Tests.EditMode.VisualTests
{
    /// <summary>
    /// Integration tests for visual systems in StationRuntime.
    /// </summary>
    [TestFixture]
    public class StationVisualIntegrationTests
    {
        private StationRuntime _runtime;

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
            var config = new StationConfig
            {
                seed = 42,
                gridWidth = 10,
                gridHeight = 10,
                roomCount = 6,
                puzzleDensity = 1.0f,
                anomalyIntensity = 0.5f
            };
            var gen = new StationGenerator(config);
            var layout = gen.Generate();
            var anomalySystem = new AnomalySystem(config.anomalyIntensity, config.seed);
            var ruleSystem = new RuleSystem();
            _runtime = new StationRuntime(config, layout, anomalySystem, ruleSystem);
            _runtime.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.ResetForTesting();
        }

        // ----------------------------------------------------------------
        // Initialization
        // ----------------------------------------------------------------

        [Test]
        public void PostProcess_IsNotNull_AfterConstruction()
        {
            Assert.IsNotNull(_runtime.PostProcess);
        }

        [Test]
        public void TerrorVisual_IsNotNull_AfterConstruction()
        {
            Assert.IsNotNull(_runtime.TerrorVisual);
        }

        [Test]
        public void ScreenFx_IsNotNull_AfterConstruction()
        {
            Assert.IsNotNull(_runtime.ScreenFx);
        }

        [Test]
        public void TerrorVisual_InitialLevel_IsZero()
        {
            Assert.AreEqual(0f, _runtime.TerrorVisual.TerrorLevel);
        }

        [Test]
        public void PostProcess_HasTerrorSource_AfterConstruction()
        {
            Assert.IsNotNull(_runtime.PostProcess.GetSource("terror"));
        }

        // ----------------------------------------------------------------
        // SetTerrorLevel
        // ----------------------------------------------------------------

        [Test]
        public void SetTerrorLevel_UpdatesTerrorVisualLevel()
        {
            _runtime.SetTerrorLevel(60f);
            Assert.AreEqual(60f, _runtime.TerrorVisual.TerrorLevel);
        }

        [Test]
        public void SetTerrorLevel_ClampsToMax100()
        {
            _runtime.SetTerrorLevel(150f);
            Assert.AreEqual(100f, _runtime.TerrorVisual.TerrorLevel);
        }

        [Test]
        public void SetTerrorLevel_ClampsToMin0()
        {
            _runtime.SetTerrorLevel(-10f);
            Assert.AreEqual(0f, _runtime.TerrorVisual.TerrorLevel);
        }

        [Test]
        public void SetTerrorLevel_UpdatesVignetteChannel()
        {
            _runtime.SetTerrorLevel(100f);
            float vignette = _runtime.PostProcess.GetChannelIntensity(PostProcessChannel.Vignette);
            Assert.AreEqual(0.6f, vignette, 0.001f);
        }

        [Test]
        public void SetTerrorLevel_UpdatesChromaticAberration()
        {
            _runtime.SetTerrorLevel(100f);
            float ca = _runtime.PostProcess.GetChannelIntensity(PostProcessChannel.ChromaticAberration);
            Assert.AreEqual(0.8f, ca, 0.001f);
        }

        [Test]
        public void SetTerrorLevel_50Percent_ScalesLinearly()
        {
            _runtime.SetTerrorLevel(50f);
            float vignette = _runtime.PostProcess.GetChannelIntensity(PostProcessChannel.Vignette);
            Assert.AreEqual(0.3f, vignette, 0.001f); // 50/100 * 0.6 = 0.3
        }

        // ----------------------------------------------------------------
        // Update
        // ----------------------------------------------------------------

        [Test]
        public void Update_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => _runtime.Update(0.016f));
        }

        [Test]
        public void Update_TicksScreenEffects()
        {
            _runtime.ScreenFx.Flash(1f, 0.1f);
            Assert.IsTrue(_runtime.ScreenFx.HasActiveEffect);

            // Advance past duration
            _runtime.Update(0.2f);
            Assert.IsFalse(_runtime.ScreenFx.HasActiveEffect);
        }

        // ----------------------------------------------------------------
        // ResetSubsystems
        // ----------------------------------------------------------------

        [Test]
        public void ResetSubsystems_ClearsTerrorLevel()
        {
            _runtime.SetTerrorLevel(80f);
            _runtime.ResetSubsystems();
            Assert.AreEqual(0f, _runtime.TerrorVisual.TerrorLevel);
        }

        [Test]
        public void ResetSubsystems_CancelsScreenEffects()
        {
            _runtime.ScreenFx.Shake(1f, 5f);
            _runtime.ResetSubsystems();
            Assert.IsFalse(_runtime.ScreenFx.HasActiveEffect);
        }

        [Test]
        public void ResetSubsystems_ClearsPostProcessSources()
        {
            _runtime.SetTerrorLevel(80f);
            _runtime.ResetSubsystems();
            // After clear, vignette should be 0
            float vignette = _runtime.PostProcess.GetChannelIntensity(PostProcessChannel.Vignette);
            Assert.AreEqual(0f, vignette);
        }

        // ----------------------------------------------------------------
        // Multiple effect sources
        // ----------------------------------------------------------------

        [Test]
        public void PostProcess_BlendsMultipleSources()
        {
            // Terror source at 50%
            _runtime.SetTerrorLevel(50f);

            // Add another source
            var customSource = new EffectSource("custom", 5);
            customSource.SetIntensity(PostProcessChannel.Vignette, 0.9f);
            _runtime.PostProcess.RegisterSource(customSource);

            // Max blending: custom (0.9) wins over terror (0.3)
            float vignette = _runtime.PostProcess.GetChannelIntensity(PostProcessChannel.Vignette);
            Assert.AreEqual(0.9f, vignette, 0.001f);
        }

        [Test]
        public void PostProcess_TerrorSource_HigherPriority()
        {
            // Terror has priority 10
            var lowSource = new EffectSource("low", 1);
            lowSource.SetIntensity(PostProcessChannel.Vignette, 0.5f);
            _runtime.PostProcess.RegisterSource(lowSource);

            _runtime.SetTerrorLevel(100f); // terror vignette = 0.6

            // Max blending: terror (0.6) wins over low (0.5)
            float vignette = _runtime.PostProcess.GetChannelIntensity(PostProcessChannel.Vignette);
            Assert.AreEqual(0.6f, vignette, 0.001f);
        }

        // ----------------------------------------------------------------
        // ScreenEffects integration
        // ----------------------------------------------------------------

        [Test]
        public void ScreenFx_Flash_IndependentOfTerror()
        {
            _runtime.SetTerrorLevel(50f);
            _runtime.ScreenFx.Flash(1f, 0.5f);

            // Both should be active independently
            Assert.AreEqual(50f, _runtime.TerrorVisual.TerrorLevel);
            Assert.IsTrue(_runtime.ScreenFx.HasActiveEffect);
            Assert.AreEqual(ScreenEffectType.Flash, _runtime.ScreenFx.CurrentEffect.Type);
        }

        [Test]
        public void ScreenFx_GetCurrentIntensity_FadesOverTime()
        {
            _runtime.ScreenFx.Flash(1f, 1f);
            float initialIntensity = _runtime.ScreenFx.GetCurrentIntensity();
            Assert.AreEqual(1f, initialIntensity, 0.01f);

            _runtime.Update(0.5f);
            float midIntensity = _runtime.ScreenFx.GetCurrentIntensity();
            Assert.Less(midIntensity, initialIntensity);
        }
    }
}
