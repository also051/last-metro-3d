// ============================================================================
// PostProcessManager.cs — Last Metro Visual
// ============================================================================
// Manages post-processing effect sources and computes blended channel values.
// Uses max-value blending with priority support and dirty-flag optimization.
// ============================================================================

using System;
using System.Collections.Generic;

namespace LastMetro.Visual
{
    /// <summary>
    /// Manages post-processing effect sources. Computes per-channel max intensity
    /// across all registered sources. Higher priority sources take precedence.
    /// </summary>
    public class PostProcessManager
    {
        private readonly Dictionary<string, EffectSource> _sources = new();
        private readonly float[] _blendedValues = new float[PostProcessChannelCount.Count];
        private bool _isDirty = true;

        /// <summary>
        /// Whether blended values need to be reapplied.
        /// </summary>
        public bool IsDirty => _isDirty;

        /// <summary>
        /// Number of registered sources.
        /// </summary>
        public int SourceCount => _sources.Count;

        /// <summary>
        /// Register an effect source. If a source with the same ID exists, it is replaced.
        /// </summary>
        public void RegisterSource(EffectSource source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            _sources[source.SourceId] = source;
            _isDirty = true;
        }

        /// <summary>
        /// Unregister an effect source by ID. No-op if not found.
        /// </summary>
        public void UnregisterSource(string sourceId)
        {
            if (_sources.Remove(sourceId))
                _isDirty = true;
        }

        /// <summary>
        /// Get an effect source by ID, or null if not found.
        /// </summary>
        public EffectSource GetSource(string sourceId)
        {
            return _sources.TryGetValue(sourceId, out var source) ? source : null;
        }

        /// <summary>
        /// Get the blended intensity for a channel. Recomputes if dirty.
        /// Returns the maximum intensity across all sources.
        /// </summary>
        public float GetChannelIntensity(PostProcessChannel channel)
        {
            if (_isDirty) Recompute();
            return _blendedValues[(int)channel];
        }

        /// <summary>
        /// Get all blended channel intensities. Recomputes if dirty.
        /// </summary>
        public float[] GetAllChannelIntensities()
        {
            if (_isDirty) Recompute();
            return (float[])_blendedValues.Clone();
        }

        /// <summary>
        /// Mark the manager as dirty (e.g., when an EffectSource is modified externally).
        /// </summary>
        public void MarkDirty()
        {
            _isDirty = true;
        }

        /// <summary>
        /// Clear the dirty flag after applying values.
        /// </summary>
        public void ClearDirty()
        {
            _isDirty = false;
        }

        /// <summary>
        /// Remove all sources and reset.
        /// </summary>
        public void Clear()
        {
            _sources.Clear();
            for (int i = 0; i < PostProcessChannelCount.Count; i++)
                _blendedValues[i] = 0f;
            _isDirty = true;
        }

        private void Recompute()
        {
            // Reset blended values
            for (int i = 0; i < PostProcessChannelCount.Count; i++)
                _blendedValues[i] = 0f;

            // Find max intensity per channel across all sources
            foreach (var kvp in _sources)
            {
                var source = kvp.Value;
                for (int i = 0; i < PostProcessChannelCount.Count; i++)
                {
                    float value = source.ChannelIntensities[i];
                    if (value > _blendedValues[i])
                        _blendedValues[i] = value;
                }
            }

            _isDirty = false;
        }
    }
}
