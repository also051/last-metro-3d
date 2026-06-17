// ============================================================================
// EffectSource.cs — Last Metro Visual
// ============================================================================
// Effect source data for post-processing blending.
// ============================================================================

using System;

namespace LastMetro.Visual
{
    /// <summary>
    /// A source of post-processing effects. Each source has a priority and
    /// per-channel intensities (0-1). Higher priority sources override lower ones.
    /// </summary>
    [Serializable]
    public class EffectSource
    {
        public string SourceId;
        public int Priority;
        public float[] ChannelIntensities;

        public EffectSource(string sourceId, int priority = 0)
        {
            SourceId = sourceId ?? throw new ArgumentNullException(nameof(sourceId));
            Priority = priority;
            ChannelIntensities = new float[PostProcessChannelCount.Count];
        }

        /// <summary>
        /// Set intensity for a specific channel.
        /// </summary>
        public void SetIntensity(PostProcessChannel channel, float intensity)
        {
            ChannelIntensities[(int)channel] = Math.Max(0f, Math.Min(1f, intensity));
        }

        /// <summary>
        /// Get intensity for a specific channel.
        /// </summary>
        public float GetIntensity(PostProcessChannel channel)
        {
            return ChannelIntensities[(int)channel];
        }

        /// <summary>
        /// Reset all channel intensities to zero.
        /// </summary>
        public void Reset()
        {
            for (int i = 0; i < PostProcessChannelCount.Count; i++)
                ChannelIntensities[i] = 0f;
        }
    }
}
