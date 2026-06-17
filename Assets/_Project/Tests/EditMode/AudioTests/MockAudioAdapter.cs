// ============================================================================
// MockAudioAdapter.cs — Last Metro Tests
// ============================================================================
// Mock implementation of IAudioAdapter for EditMode tests.
// Tracks all calls for verification without Unity audio dependencies.
// ============================================================================

using System.Collections.Generic;
using LastMetro.Audio;

namespace LastMetro.Tests.EditMode.AudioTests
{
    /// <summary>
    /// Mock audio adapter that tracks all playback and volume calls.
    /// </summary>
    public class MockAudioAdapter : IAudioAdapter
    {
        // ── Call tracking ────────────────────────────────────────────

        public int NextHandle = 1;

        public List<(string clipId, AudioCategory category, float volumeScale)> SFXCalls = new();
        public List<int> StoppedSfxHandles = new();

        public List<(string clipId, AudioCategory category, float volume)> LoopStarts = new();
        public List<(int handle, float fadeDuration)> LoopStops = new();
        public List<(int handle, float targetVolume, float fadeDuration)> LoopVolumeSets = new();
        public List<int> ActiveLoops = new();

        public List<(string trackId, float fadeDuration)> BGMPlays = new();
        public List<float> BGMStops = new();
        public string CurrentBGM;
        public bool BGMPlaying;

        public List<AudioVolumeSettings> AppliedSettings = new();
        public AudioVolumeSettings CurrentSettings = AudioVolumeSettings.Default;
        public List<(float volume, float fade)> MasterVolumeSets = new();
        public List<(AudioCategory category, float volume, float fade)> CategoryVolumeSets = new();

        public List<float> StopAllCalls = new();

        // ── IAudioAdapter implementation ─────────────────────────────

        public int PlaySFX(string clipId, AudioCategory category, float volumeScale = 1f)
        {
            int handle = NextHandle++;
            SFXCalls.Add((clipId, category, volumeScale));
            return handle;
        }

        public void StopSFX(int handle)
        {
            StoppedSfxHandles.Add(handle);
        }

        public int StartLoop(string clipId, AudioCategory category, float volume = 1f)
        {
            int handle = NextHandle++;
            LoopStarts.Add((clipId, category, volume));
            ActiveLoops.Add(handle);
            return handle;
        }

        public void StopLoop(int handle, float fadeDuration = 0f)
        {
            LoopStops.Add((handle, fadeDuration));
            ActiveLoops.Remove(handle);
        }

        public void SetLoopVolume(int handle, float targetVolume, float fadeDuration = 0f)
        {
            LoopVolumeSets.Add((handle, targetVolume, fadeDuration));
        }

        public void PlayBGM(string trackId, float fadeDuration = 1f)
        {
            BGMPlays.Add((trackId, fadeDuration));
            CurrentBGM = trackId;
            BGMPlaying = true;
        }

        public void StopBGM(float fadeDuration = 1f)
        {
            BGMStops.Add(fadeDuration);
            CurrentBGM = null;
            BGMPlaying = false;
        }

        public bool IsBGMPlaying => BGMPlaying;
        public string CurrentBGMTrack => CurrentBGM;

        public void ApplyVolumeSettings(AudioVolumeSettings settings)
        {
            AppliedSettings.Add(settings);
            CurrentSettings = settings;
        }

        public AudioVolumeSettings CurrentVolumeSettings => CurrentSettings;

        public void SetMasterVolume(float volume, float fadeDuration = 0f)
        {
            MasterVolumeSets.Add((volume, fadeDuration));
            CurrentSettings.Master = volume;
        }

        public void SetCategoryVolume(AudioCategory category, float volume, float fadeDuration = 0f)
        {
            CategoryVolumeSets.Add((category, volume, fadeDuration));
        }

        public bool IsLoopPlaying(int handle)
        {
            return ActiveLoops.Contains(handle);
        }

        public void StopAll(float fadeDuration = 0f)
        {
            StopAllCalls.Add(fadeDuration);
            ActiveLoops.Clear();
            BGMPlaying = false;
            CurrentBGM = null;
        }

        // ── Test helpers ─────────────────────────────────────────────

        public void Reset()
        {
            NextHandle = 1;
            SFXCalls.Clear();
            StoppedSfxHandles.Clear();
            LoopStarts.Clear();
            LoopStops.Clear();
            LoopVolumeSets.Clear();
            ActiveLoops.Clear();
            BGMPlays.Clear();
            BGMStops.Clear();
            AppliedSettings.Clear();
            MasterVolumeSets.Clear();
            CategoryVolumeSets.Clear();
            StopAllCalls.Clear();
            CurrentSettings = AudioVolumeSettings.Default;
            CurrentBGM = null;
            BGMPlaying = false;
        }
    }
}
