// ============================================================================
// PostProcessChannel.cs — Last Metro Visual
// ============================================================================
// Post-processing effect channels. 11 channels for URP Volume blending.
// ============================================================================

namespace LastMetro.Visual
{
    /// <summary>
    /// Post-processing effect channels. Each channel maps to a URP Volume parameter.
    /// </summary>
    public enum PostProcessChannel
    {
        Vignette = 0,
        ChromaticAberration = 1,
        Bloom = 2,
        ColorGrading = 3,
        MotionBlur = 4,
        LensDistortion = 5,
        FilmGrain = 6,
        ShadowsMidtonesHighlights = 7,
        DepthOfField = 8,
        PaniniProjection = 9,
        Noise = 10
    }

    /// <summary>
    /// Number of post-processing channels.
    /// </summary>
    public static class PostProcessChannelCount
    {
        public const int Count = 11;
    }
}
