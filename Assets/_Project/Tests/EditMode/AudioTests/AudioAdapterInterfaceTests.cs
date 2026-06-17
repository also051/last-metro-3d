// ============================================================================
// AudioAdapterInterfaceTests.cs — Last Metro Tests
// ============================================================================
// Verifies IAudioAdapter interface contract and AudioCategory enum values.
// ============================================================================

using NUnit.Framework;
using LastMetro.Audio;

namespace LastMetro.Tests.EditMode.AudioTests
{
    [TestFixture]
    public class AudioAdapterInterfaceTests
    {
        [Test]
        public void IAudioAdapter_HasPlaySFX()
        {
            var adapter = new MockAudioAdapter();
            int handle = adapter.PlaySFX("test", AudioCategory.SFX);
            Assert.Greater(handle, 0);
            Assert.AreEqual(1, adapter.SFXCalls.Count);
        }

        [Test]
        public void IAudioAdapter_HasStartLoop()
        {
            var adapter = new MockAudioAdapter();
            int handle = adapter.StartLoop("loop", AudioCategory.Ambient);
            Assert.Greater(handle, 0);
            Assert.IsTrue(adapter.IsLoopPlaying(handle));
        }

        [Test]
        public void IAudioAdapter_HasStopLoop()
        {
            var adapter = new MockAudioAdapter();
            int handle = adapter.StartLoop("loop", AudioCategory.Ambient);
            adapter.StopLoop(handle);
            Assert.IsFalse(adapter.IsLoopPlaying(handle));
        }

        [Test]
        public void IAudioAdapter_HasPlayBGM()
        {
            var adapter = new MockAudioAdapter();
            adapter.PlayBGM("music_01");
            Assert.IsTrue(adapter.IsBGMPlaying);
            Assert.AreEqual("music_01", adapter.CurrentBGMTrack);
        }

        [Test]
        public void IAudioAdapter_HasStopBGM()
        {
            var adapter = new MockAudioAdapter();
            adapter.PlayBGM("music_01");
            adapter.StopBGM();
            Assert.IsFalse(adapter.IsBGMPlaying);
        }

        [Test]
        public void IAudioAdapter_HasSetMasterVolume()
        {
            var adapter = new MockAudioAdapter();
            adapter.SetMasterVolume(0.5f);
            Assert.AreEqual(1, adapter.MasterVolumeSets.Count);
        }

        [Test]
        public void IAudioAdapter_HasApplyVolumeSettings()
        {
            var adapter = new MockAudioAdapter();
            var settings = AudioVolumeSettings.Default;
            adapter.ApplyVolumeSettings(settings);
            Assert.AreEqual(1, adapter.AppliedSettings.Count);
        }

        [Test]
        public void AudioCategory_HasExpectedValues()
        {
            Assert.AreEqual(0, (int)AudioCategory.BGM);
            Assert.AreEqual(1, (int)AudioCategory.SFX);
            Assert.AreEqual(2, (int)AudioCategory.Ambient);
            Assert.AreEqual(3, (int)AudioCategory.Voice);
            Assert.AreEqual(4, (int)AudioCategory.UI);
        }

        [Test]
        public void AudioEvents_BGMChangedEvent_HasFields()
        {
            var evt = new LastMetro.Events.Audio.BGMChangedEvent("old", "new", 2f);
            Assert.AreEqual("old", evt.OldTrack);
            Assert.AreEqual("new", evt.NewTrack);
            Assert.AreEqual(2f, evt.FadeDuration);
        }

        [Test]
        public void AudioEvents_TerrorLevelChangedEvent_HasFields()
        {
            var evt = new LastMetro.Events.Audio.TerrorLevelChangedEvent(
                10f, 50f, LastMetro.Events.Audio.TerrorSource.Anomaly);
            Assert.AreEqual(10f, evt.OldLevel);
            Assert.AreEqual(50f, evt.NewLevel);
            Assert.AreEqual(LastMetro.Events.Audio.TerrorSource.Anomaly, evt.Source);
        }
    }
}
