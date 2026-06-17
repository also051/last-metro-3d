// ============================================================================
// NullAudioAdapter.cs — Last Metro Audio
// ============================================================================
// No-op implementation of IAudioAdapter. Used as default when no real audio
// backend is configured, and in tests that don't verify audio calls.
// ============================================================================

namespace LastMetro.Audio
{
    /// <summary>
    /// No-op audio adapter. All methods are safe to call but produce no output.
    /// </summary>
    public class NullAudioAdapter : IAudioAdapter
    {
        private int _nextHandle;

        public int PlaySFX(string clipId, AudioCategory category, float volumeScale = 1f) => _nextHandle++;
        public void StopSFX(int handle) { }
        public int StartLoop(string clipId, AudioCategory category, float volume = 1f) => _nextHandle++;
        public void StopLoop(int handle, float fadeDuration = 0f) { }
        public void SetLoopVolume(int handle, float targetVolume, float fadeDuration = 0f) { }
        public void PlayBGM(string trackId, float fadeDuration = 1f) { }
        public void StopBGM(float fadeDuration = 1f) { }
        public bool IsBGMPlaying => false;
        public string CurrentBGMTrack => null;
        public void ApplyVolumeSettings(AudioVolumeSettings settings) { }
        public AudioVolumeSettings CurrentVolumeSettings => AudioVolumeSettings.Default;
        public void SetMasterVolume(float volume, float fadeDuration = 0f) { }
        public void SetCategoryVolume(AudioCategory category, float volume, float fadeDuration = 0f) { }
        public bool IsLoopPlaying(int handle) => false;
        public void StopAll(float fadeDuration = 0f) { }
    }
}
