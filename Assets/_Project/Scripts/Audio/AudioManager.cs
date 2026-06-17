// ============================================================================
// AudioManager.cs — Last Metro Audio
// ============================================================================
// Facade for the audio system. Owns AmbientManager, TerrorDirector, and
// AudioMixerManager. Provides a single entry point for audio operations.
// ============================================================================

using System;

namespace LastMetro.Audio
{
    /// <summary>
    /// Central audio manager. Coordinates ambient, terror, and mixer subsystems.
    /// </summary>
    public class AudioManager
    {
        public IAudioAdapter Adapter { get; }
        public AmbientManager Ambient { get; }
        public TerrorDirector Terror { get; }
        public AudioMixerManager Mixer { get; }

        public AudioManager(IAudioAdapter adapter)
        {
            Adapter = adapter ?? throw new ArgumentNullException(nameof(adapter));
            Ambient = new AmbientManager(adapter);
            Terror = new TerrorDirector(adapter, Ambient);
            Mixer = new AudioMixerManager(adapter);
        }

        /// <summary>
        /// Update all audio subsystems. Call each frame/tick.
        /// </summary>
        public void Update(float deltaTime)
        {
            Terror.Tick();
            Mixer.Tick();
        }

        /// <summary>
        /// Notify audio system that a player entered a room.
        /// </summary>
        public void OnPlayerEnterRoom(Station.RoomType roomType)
        {
            // Room type can influence ambient profile selection
            // For now, this is a hook for future expansion
        }

        /// <summary>
        /// Notify audio system that a player left a room.
        /// </summary>
        public void OnPlayerLeaveRoom()
        {
            // Hook for future expansion
        }

        /// <summary>
        /// Reset all audio state (e.g., on run end).
        /// </summary>
        public void Reset()
        {
            Terror.Reset();
            Ambient.StopAllLayers();
            Mixer.ResetToDefaults();
        }
    }
}
