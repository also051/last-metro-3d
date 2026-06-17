// ============================================================================
// AudioEvents.cs — Last Metro Foundation
// ============================================================================
// Audio event structs for cross-system communication via EventBus.
// All events are readonly structs.
// ============================================================================

namespace LastMetro.Events.Audio
{
    /// <summary>
    /// Published when BGM changes.
    /// </summary>
    public readonly struct BGMChangedEvent
    {
        public readonly string OldTrack;
        public readonly string NewTrack;
        public readonly float FadeDuration;

        public BGMChangedEvent(string oldTrack, string newTrack, float fadeDuration)
        {
            OldTrack = oldTrack;
            NewTrack = newTrack;
            FadeDuration = fadeDuration;
        }
    }

    /// <summary>
    /// Published when ambient sound profile changes.
    /// </summary>
    public readonly struct AmbientChangedEvent
    {
        public readonly string ProfileName;
        public readonly float BlendDuration;

        public AmbientChangedEvent(string profileName, float blendDuration)
        {
            ProfileName = profileName;
            BlendDuration = blendDuration;
        }
    }

    /// <summary>
    /// Published when terror level changes significantly.
    /// </summary>
    public readonly struct TerrorLevelChangedEvent
    {
        public readonly float OldLevel;
        public readonly float NewLevel;
        public readonly TerrorSource Source;

        public TerrorLevelChangedEvent(float oldLevel, float newLevel, TerrorSource source)
        {
            OldLevel = oldLevel;
            NewLevel = newLevel;
            Source = source;
        }
    }

    /// <summary>
    /// Published when a one-shot SFX should play.
    /// </summary>
    public readonly struct PlaySFXEvent
    {
        public readonly string SfxId;
        public readonly float VolumeScale;
        public readonly bool Interrupt;

        public PlaySFXEvent(string sfxId, float volumeScale = 1f, bool interrupt = false)
        {
            SfxId = sfxId;
            VolumeScale = volumeScale;
            Interrupt = interrupt;
        }
    }

    /// <summary>
    /// Terror level source categories.
    /// </summary>
    public enum TerrorSource
    {
        None = 0,
        Anomaly = 1,
        Entity = 2,
        Darkness = 3,
        Sanity = 4,
        Event = 5
    }
}
