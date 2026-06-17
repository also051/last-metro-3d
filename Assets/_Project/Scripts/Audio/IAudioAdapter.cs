// ============================================================================
// IAudioAdapter.cs — Last Metro Audio
// ============================================================================
// Abstracts Unity AudioSource / FMOD calls behind a testable interface.
// AmbientManager and TerrorDirector depend only on this, not on Unity audio.
// ============================================================================

namespace LastMetro.Audio
{
    /// <summary>
    /// Audio categories for volume grouping and mixer routing.
    /// </summary>
    public enum AudioCategory
    {
        BGM = 0,
        SFX = 1,
        Ambient = 2,
        Voice = 3,
        UI = 4
    }

    /// <summary>
    /// Per-category volume settings (0-1 range).
    /// </summary>
    public struct AudioVolumeSettings
    {
        public float Master;
        public float BGM;
        public float SFX;
        public float Ambient;
        public float Voice;
        public float UI;

        /// <summary>
        /// Returns effective volume for a category (Master * Category).
        /// </summary>
        public float GetEffective(AudioCategory category)
        {
            float cat = category switch
            {
                AudioCategory.BGM => BGM,
                AudioCategory.SFX => SFX,
                AudioCategory.Ambient => Ambient,
                AudioCategory.Voice => Voice,
                AudioCategory.UI => UI,
                _ => 1f
            };
            return Master * cat;
        }

        /// <summary>
        /// Default settings: all at full volume.
        /// </summary>
        public static AudioVolumeSettings Default => new AudioVolumeSettings
        {
            Master = 1f,
            BGM = 0.8f,
            SFX = 1f,
            Ambient = 0.7f,
            Voice = 1f,
            UI = 0.8f
        };
    }

    /// <summary>
    /// Adapter interface for audio playback. Implementations wrap Unity AudioSource
    /// or FMOD; tests use mocks.
    /// </summary>
    public interface IAudioAdapter
    {
        // ── One-shot playback ────────────────────────────────────────

        /// <summary>
        /// Play a one-shot sound effect. Returns a playback handle for tracking.
        /// </summary>
        int PlaySFX(string clipId, AudioCategory category, float volumeScale = 1f);

        /// <summary>
        /// Stop a playing one-shot by handle.
        /// </summary>
        void StopSFX(int handle);

        // ── Looping playback ─────────────────────────────────────────

        /// <summary>
        /// Start a looping sound (e.g. ambient layer). Returns a loop handle.
        /// </summary>
        int StartLoop(string clipId, AudioCategory category, float volume = 1f);

        /// <summary>
        /// Stop a looping sound by handle, optionally with fade-out.
        /// </summary>
        void StopLoop(int handle, float fadeDuration = 0f);

        /// <summary>
        /// Update the volume of a looping sound.
        /// </summary>
        void SetLoopVolume(int handle, float targetVolume, float fadeDuration = 0f);

        // ── BGM ──────────────────────────────────────────────────────

        /// <summary>
        /// Play background music, crossfading from the current track.
        /// </summary>
        void PlayBGM(string trackId, float fadeDuration = 1f);

        /// <summary>
        /// Stop background music with fade-out.
        /// </summary>
        void StopBGM(float fadeDuration = 1f);

        /// <summary>
        /// Check if BGM is currently playing.
        /// </summary>
        bool IsBGMPlaying { get; }

        /// <summary>
        /// Current BGM track ID, or null if none.
        /// </summary>
        string CurrentBGMTrack { get; }

        // ── Volume control ───────────────────────────────────────────

        /// <summary>
        /// Apply volume settings to all categories.
        /// </summary>
        void ApplyVolumeSettings(AudioVolumeSettings settings);

        /// <summary>
        /// Get current volume settings.
        /// </summary>
        AudioVolumeSettings CurrentVolumeSettings { get; }

        /// <summary>
        /// Set master volume (0-1).
        /// </summary>
        void SetMasterVolume(float volume, float fadeDuration = 0f);

        /// <summary>
        /// Set category volume (0-1).
        /// </summary>
        void SetCategoryVolume(AudioCategory category, float volume, float fadeDuration = 0f);

        // ── Query ────────────────────────────────────────────────────

        /// <summary>
        /// Check if a loop handle is still playing.
        /// </summary>
        bool IsLoopPlaying(int handle);

        /// <summary>
        /// Stop all sounds across all categories.
        /// </summary>
        void StopAll(float fadeDuration = 0f);
    }
}
