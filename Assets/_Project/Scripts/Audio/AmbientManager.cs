// ============================================================================
// AmbientManager.cs — Last Metro Audio
// ============================================================================
// Manages ambient sound layers per station.  Layered ambient system:
//   - Base layer: constant station hum (always playing)
//   - Detail layers: per-theme additions (drips, creaks, PA announcements)
//   - Anomaly overlay: activated when anomalies are nearby
//
// Depends on IAudioAdapter (injectable for tests).
// ============================================================================

using System;
using System.Collections.Generic;

namespace LastMetro.Audio
{
    /// <summary>
    /// Ambient sound profile: defines which layers to play for a station theme.
    /// </summary>
    [Serializable]
    public class AmbientProfile
    {
        public string ProfileName;
        public string BaseLayerClipId;
        public List<string> DetailLayerClipIds = new List<string>();
        public string AnomalyOverlayClipId;
        public float BaseVolume = 0.6f;
        public float DetailVolume = 0.3f;
        public float AnomalyOverlayVolume = 0.5f;
    }

    /// <summary>
    /// Manages ambient sound layers for the current station.
    /// </summary>
    public class AmbientManager
    {
        private readonly IAudioAdapter _adapter;
        private readonly Dictionary<string, AmbientProfile> _profiles = new Dictionary<string, AmbientProfile>();

        private string _activeProfileName;
        private AmbientProfile _activeProfile;
        private int _baseLoopHandle = -1;
        private readonly List<int> _detailLoopHandles = new List<int>();
        private int _anomalyOverlayHandle = -1;
        private bool _anomalyOverlayActive;

        // Injectable time source for tests
        private Func<float> _timeSource;

        public AmbientManager(IAudioAdapter adapter, Func<float> timeSource = null)
        {
            _adapter = adapter ?? throw new ArgumentNullException(nameof(adapter));
            _timeSource = timeSource ?? (() => UnityEngine.Time.time);
        }

        // ── Profile registration ─────────────────────────────────────

        /// <summary>
        /// Register an ambient profile (e.g., per station theme).
        /// </summary>
        public void RegisterProfile(AmbientProfile profile)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (string.IsNullOrEmpty(profile.ProfileName))
                throw new ArgumentException("Profile name cannot be empty.");

            _profiles[profile.ProfileName] = profile;
        }

        /// <summary>
        /// Check if a profile is registered.
        /// </summary>
        public bool HasProfile(string profileName)
        {
            return _profiles.ContainsKey(profileName);
        }

        /// <summary>
        /// Get the active profile name, or null if none.
        /// </summary>
        public string ActiveProfileName => _activeProfileName;

        // ── Activation ───────────────────────────────────────────────

        /// <summary>
        /// Switch to an ambient profile. Stops previous layers and starts new ones.
        /// </summary>
        public void ActivateProfile(string profileName, float blendDuration = 1f)
        {
            if (!_profiles.TryGetValue(profileName, out var profile))
                throw new ArgumentException($"Ambient profile '{profileName}' not registered.");

            // Stop previous layers
            StopAllLayers(blendDuration);

            _activeProfileName = profileName;
            _activeProfile = profile;

            // Start base layer
            if (!string.IsNullOrEmpty(profile.BaseLayerClipId))
                _baseLoopHandle = _adapter.StartLoop(profile.BaseLayerClipId, AudioCategory.Ambient, profile.BaseVolume);

            // Start detail layers
            _detailLoopHandles.Clear();
            if (profile.DetailLayerClipIds != null)
            {
                foreach (var clipId in profile.DetailLayerClipIds)
                {
                    if (!string.IsNullOrEmpty(clipId))
                    {
                        int handle = _adapter.StartLoop(clipId, AudioCategory.Ambient, profile.DetailVolume);
                        _detailLoopHandles.Add(handle);
                    }
                }
            }
        }

        /// <summary>
        /// Stop all ambient layers.
        /// </summary>
        public void StopAllLayers(float fadeDuration = 0.5f)
        {
            if (_baseLoopHandle >= 0)
            {
                _adapter.StopLoop(_baseLoopHandle, fadeDuration);
                _baseLoopHandle = -1;
            }

            foreach (var handle in _detailLoopHandles)
            {
                _adapter.StopLoop(handle, fadeDuration);
            }
            _detailLoopHandles.Clear();

            StopAnomalyOverlay(fadeDuration);

            _activeProfileName = null;
            _activeProfile = null;
        }

        // ── Anomaly overlay ──────────────────────────────────────────

        /// <summary>
        /// Activate anomaly overlay sound (creepy drone when anomalies nearby).
        /// </summary>
        public void ActivateAnomalyOverlay(float fadeInDuration = 0.5f)
        {
            if (_activeProfile == null) return;
            if (_anomalyOverlayActive) return;
            if (string.IsNullOrEmpty(_activeProfile.AnomalyOverlayClipId)) return;

            _anomalyOverlayHandle = _adapter.StartLoop(
                _activeProfile.AnomalyOverlayClipId,
                AudioCategory.Ambient,
                0f);
            _adapter.SetLoopVolume(_anomalyOverlayHandle, _activeProfile.AnomalyOverlayVolume, fadeInDuration);
            _anomalyOverlayActive = true;
        }

        /// <summary>
        /// Deactivate anomaly overlay sound.
        /// </summary>
        public void StopAnomalyOverlay(float fadeOutDuration = 0.5f)
        {
            if (!_anomalyOverlayActive) return;

            if (_anomalyOverlayHandle >= 0)
                _adapter.StopLoop(_anomalyOverlayHandle, fadeOutDuration);

            _anomalyOverlayHandle = -1;
            _anomalyOverlayActive = false;
        }

        /// <summary>
        /// Check if anomaly overlay is active.
        /// </summary>
        public bool IsAnomalyOverlayActive => _anomalyOverlayActive;

        // ── Volume adjustment ────────────────────────────────────────

        /// <summary>
        /// Set ambient volume scale (applies to base layer).
        /// </summary>
        public void SetAmbientVolume(float volume, float fadeDuration = 0f)
        {
            if (_baseLoopHandle >= 0)
                _adapter.SetLoopVolume(_baseLoopHandle, volume, fadeDuration);
        }

        // ── Queries ──────────────────────────────────────────────────

        /// <summary>
        /// Check if ambient is currently playing.
        /// </summary>
        public bool IsPlaying => _baseLoopHandle >= 0 && _adapter.IsLoopPlaying(_baseLoopHandle);

        /// <summary>
        /// Get count of active detail layers.
        /// </summary>
        public int ActiveDetailLayerCount
        {
            get
            {
                int count = 0;
                foreach (var h in _detailLoopHandles)
                    if (_adapter.IsLoopPlaying(h)) count++;
                return count;
            }
        }
    }
}
