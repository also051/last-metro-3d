// ============================================================================
// AnalyticsTrackerTests — 分析追踪器测试
// ============================================================================

using NUnit.Framework;
using System.Collections.Generic;
using LastMetro.Core;

namespace LastMetro.Tests.EditMode
{
    [TestFixture]
    public sealed class AnalyticsTrackerTests
    {
        private float _time;
        private AnalyticsTracker _tracker;

        [SetUp]
        public void SetUp()
        {
            _time = 100f;
            _tracker = new AnalyticsTracker(() => _time);
        }

        [Test]
        public void Track_RecordsEvent()
        {
            _tracker.Track("test_event");
            Assert.AreEqual(1, _tracker.BufferedEventCount);
        }

        [Test]
        public void Track_Disabled_DoesNothing()
        {
            _tracker.Enabled = false;
            _tracker.Track("test_event");
            Assert.AreEqual(0, _tracker.BufferedEventCount);
        }

        [Test]
        public void Track_FiresEvent()
        {
            string trackedName = null;
            _tracker.OnEventTracked += evt => trackedName = evt.Name;
            _tracker.Track("test_event");
            Assert.AreEqual("test_event", trackedName);
        }

        [Test]
        public void Track_WithCategory_SetsCategory()
        {
            AnalyticsCategory? cat = null;
            _tracker.OnEventTracked += evt => cat = evt.Category;
            _tracker.Track("test", AnalyticsCategory.Error);
            Assert.AreEqual(AnalyticsCategory.Error, cat);
        }

        [Test]
        public void Track_WithParams_SetsValues()
        {
            AnalyticsEvent captured = default;
            _tracker.OnEventTracked += evt => captured = evt;
            _tracker.Track("test", AnalyticsCategory.Gameplay, e =>
            {
                e.SetString("key1", "value1");
                e.SetFloat("key2", 3.14f);
                e.SetInt("key3", 42);
            });
            Assert.AreEqual("value1", captured.StringParams["key1"]);
            Assert.AreEqual(3.14f, captured.FloatParams["key2"], 0.01f);
            Assert.AreEqual(42, captured.IntParams["key3"]);
        }

        [Test]
        public void TrackGameplay_SetsCategory()
        {
            AnalyticsCategory? cat = null;
            _tracker.OnEventTracked += evt => cat = evt.Category;
            _tracker.TrackGameplay("jump");
            Assert.AreEqual(AnalyticsCategory.Gameplay, cat);
        }

        [Test]
        public void TrackGameplay_WithParams()
        {
            AnalyticsEvent captured = default;
            _tracker.OnEventTracked += evt => captured = evt;
            _tracker.TrackGameplay("pickup", "item", "key");
            Assert.AreEqual("key", captured.StringParams["item"]);
        }

        [Test]
        public void TrackError_SetsCategory()
        {
            AnalyticsCategory? cat = null;
            _tracker.OnEventTracked += evt => cat = evt.Category;
            _tracker.TrackError("crash", "null ref");
            Assert.AreEqual(AnalyticsCategory.Error, cat);
        }

        [Test]
        public void TrackPerformance_SetsValue()
        {
            float? val = null;
            _tracker.OnEventTracked += evt => val = evt.FloatParams["value"];
            _tracker.TrackPerformance("fps", 60f);
            Assert.AreEqual(60f, val);
        }

        // ---- 会话 ----

        [Test]
        public void StartSession_ReturnsId()
        {
            var id = _tracker.StartSession();
            Assert.IsNotNull(id);
            Assert.IsTrue(id.Length > 0);
        }

        [Test]
        public void StartSession_FiresEvent()
        {
            bool fired = false;
            _tracker.OnSessionStarted += _ => fired = true;
            _tracker.StartSession();
            Assert.IsTrue(fired);
        }

        [Test]
        public void EndSession_FiresEvent()
        {
            SessionData? ended = null;
            _tracker.OnSessionEnded += s => ended = s;
            _tracker.StartSession();
            _time += 60f;
            _tracker.EndSession("completed");
            Assert.IsNotNull(ended);
            Assert.AreEqual("completed", ended.Value.EndReason);
        }

        [Test]
        public void EndSession_SetsDuration()
        {
            SessionData? ended = null;
            _tracker.OnSessionEnded += s => ended = s;
            _tracker.StartSession();
            _time += 120f;
            _tracker.EndSession();
            Assert.AreEqual(120f, ended.Value.Duration, 0.1f);
        }

        [Test]
        public void EndSession_NoSession_DoesNothing()
        {
            bool fired = false;
            _tracker.OnSessionEnded += _ => fired = true;
            _tracker.EndSession();
            Assert.IsFalse(fired);
        }

        [Test]
        public void RecordDeath_IncrementsCount()
        {
            _tracker.StartSession();
            _tracker.RecordDeath();
            _tracker.RecordDeath();
            Assert.AreEqual(2, _tracker.GetCurrentSession().DeathCount);
        }

        [Test]
        public void RecordRoomVisited_IncrementsCount()
        {
            _tracker.StartSession();
            _tracker.RecordRoomVisited();
            Assert.AreEqual(1, _tracker.GetCurrentSession().RoomsVisited);
        }

        [Test]
        public void RecordAnomalyDetected_IncrementsCount()
        {
            _tracker.StartSession();
            _tracker.RecordAnomalyDetected();
            Assert.AreEqual(1, _tracker.GetCurrentSession().AnomaliesDetected);
        }

        [Test]
        public void RecordPuzzleSolved_IncrementsCount()
        {
            _tracker.StartSession();
            _tracker.RecordPuzzleSolved();
            Assert.AreEqual(1, _tracker.GetCurrentSession().PuzzlesSolved);
        }

        [Test]
        public void SetScore_UpdatesSession()
        {
            _tracker.StartSession();
            _tracker.SetScore(1500f);
            Assert.AreEqual(1500f, _tracker.GetCurrentSession().Score);
        }

        // ---- 缓冲 ----

        [Test]
        public void Flush_SendsToBackends()
        {
            var backend = new MockBackend();
            _tracker.AddBackend(backend);
            _tracker.Track("test");
            _tracker.Flush();
            Assert.AreEqual(1, backend.ReceivedEvents.Count);
        }

        [Test]
        public void Flush_ClearsBuffer()
        {
            _tracker.Track("test");
            _tracker.Flush();
            Assert.AreEqual(0, _tracker.BufferedEventCount);
        }

        [Test]
        public void Flush_Empty_DoesNothing()
        {
            var backend = new MockBackend();
            _tracker.AddBackend(backend);
            _tracker.Flush();
            Assert.AreEqual(0, backend.ReceivedEvents.Count);
        }

        [Test]
        public void AddBackend_IncreasesCount()
        {
            _tracker.AddBackend(new MockBackend());
            Assert.AreEqual(1, _tracker.BackendCount);
        }

        [Test]
        public void RemoveBackend_DecreasesCount()
        {
            var backend = new MockBackend();
            _tracker.AddBackend(backend);
            _tracker.RemoveBackend(backend);
            Assert.AreEqual(0, _tracker.BackendCount);
        }

        [Test]
        public void AutoFlush_TriggersOnTick()
        {
            _tracker.SetAutoFlushInterval(10f);
            var backend = new MockBackend();
            _tracker.AddBackend(backend);
            _tracker.Track("test");
            _time += 11f;
            _tracker.Tick(1f);
            Assert.AreEqual(1, backend.ReceivedEvents.Count);
        }

        [Test]
        public void MaxBufferSize_TriggersFlush()
        {
            _tracker.SetMaxBufferSize(3);
            var backend = new MockBackend();
            _tracker.AddBackend(backend);
            _tracker.Track("a");
            _tracker.Track("b");
            _tracker.Track("c"); // triggers flush
            Assert.AreEqual(3, backend.ReceivedEvents.Count);
        }

        [Test]
        public void ClearBuffer_RemovesEvents()
        {
            _tracker.Track("test");
            _tracker.ClearBuffer();
            Assert.AreEqual(0, _tracker.BufferedEventCount);
        }

        [Test]
        public void BackendException_DoesNotBreakTracker()
        {
            _tracker.AddBackend(new ThrowingBackend());
            _tracker.Track("test");
            _tracker.Flush(); // should not throw
            Assert.Pass();
        }

        [Test]
        public void GetBufferedEvents_ReturnsEvents()
        {
            _tracker.Track("a");
            _tracker.Track("b");
            Assert.AreEqual(2, _tracker.GetBufferedEvents().Count);
        }

        // ---- Mock ----

        private class MockBackend : IAnalyticsBackend
        {
            public List<AnalyticsEvent> ReceivedEvents = new List<AnalyticsEvent>();
            public SessionData? LastSessionStart;
            public SessionData? LastSessionEnd;
            public int FlushCount;

            public void SendEvent(AnalyticsEvent evt) => ReceivedEvents.Add(evt);
            public void SendSessionStart(SessionData session) => LastSessionStart = session;
            public void SendSessionEnd(SessionData session) => LastSessionEnd = session;
            public void Flush() => FlushCount++;
        }

        private class ThrowingBackend : IAnalyticsBackend
        {
            public void SendEvent(AnalyticsEvent evt) => throw new System.Exception("boom");
            public void SendSessionStart(SessionData session) => throw new System.Exception("boom");
            public void SendSessionEnd(SessionData session) => throw new System.Exception("boom");
            public void Flush() => throw new System.Exception("boom");
        }
    }
}
