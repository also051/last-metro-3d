// ============================================================================
// TerrorVisualEffects.cs — Last Metro Visual
// ============================================================================
// Maps terror level to post-processing effects. Increases vignette,
// chromatic aberration, and color grading based on terror intensity.
// ============================================================================

using System;

namespace LastMetro.Visual
{
    /// <summary>
    /// Terror visual tier thresholds.
    /// </summary>
    public static class TerrorVisualThresholds
    {
        public const float Calm = 0f;
        public const float Uneasy = 25f;
        public const float Tense = 50f;
        public const float Panic = 75f;
    }

    /// <summary>
    /// Applies visual effects based on terror level. Registers as an EffectSource
    /// on the PostProcessManager.
    /// </summary>
    public class TerrorVisualEffects
    {
        public const string SourceId = "terror";
        public const int Priority = 10;

        private readonly PostProcessManager _postProcess;
        private EffectSource _source;
        private float _terrorLevel;

        public float TerrorLevel => _terrorLevel;

        public TerrorVisualEffects(PostProcessManager postProcess)
        {
            _postProcess = postProcess ?? throw new ArgumentNullException(nameof(postProcess));
            _source = new EffectSource(SourceId, Priority);
            _postProcess.RegisterSource(_source);
        }

        /// <summary>
        /// Update terror level and recalculate visual effects.
        /// </summary>
        public void SetTerrorLevel(float level)
        {
            _terrorLevel = Math.Max(0f, Math.Min(100f, level));
            UpdateEffects();
        }

        /// <summary>
        /// Reset all visual effects.
        /// </summary>
        public void Reset()
        {
            _terrorLevel = 0f;
            _source.Reset();
        }

        private void UpdateEffects()
        {
            float t = _terrorLevel / 100f;

            // Vignette: 0 → 0.6
            _source.SetIntensity(PostProcessChannel.Vignette, t * 0.6f);

            // Chromatic aberration: 0 → 0.8
            _source.SetIntensity(PostProcessChannel.ChromaticAberration, t * 0.8f);

            // Bloom: 0 → 0.3
            _source.SetIntensity(PostProcessChannel.Bloom, t * 0.3f);

            // Film grain: 0 → 0.5
            _source.SetIntensity(PostProcessChannel.FilmGrain, t * 0.5f);

            // Lens distortion: 0 → 0.4
            _source.SetIntensity(PostProcessChannel.LensDistortion, t * 0.4f);

            // Notify manager that source changed
            _postProcess.MarkDirty();
        }
    }
}
