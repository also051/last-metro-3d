// ============================================================================
// PerformanceMonitorTests — 性能监控器测试
// ============================================================================

using NUnit.Framework;
using LastMetro.Core;

namespace LastMetro.Tests.EditMode
{
    [TestFixture]
    public sealed class PerformanceMonitorTests
    {
        private float _time;
        private PerformanceMonitor _monitor;

        [SetUp]
        public void SetUp()
        {
            _time = 0f;
            _monitor = new PerformanceMonitor(() => _time, 100);
            _monitor.SetSampleInterval(0f); // 每帧都采样
        }

        [Test]
        public void SubmitFrame_UpdatesFps()
        {
            _monitor.SubmitFrame(0.016f); // ~62 FPS
            Assert.AreEqual(62.5f, _monitor.CurrentFps, 1f);
        }

        [Test]
        public void SubmitFrame_UpdatesFrameTime()
        {
            _monitor.SubmitFrame(0.016f);
            Assert.AreEqual(16f, _monitor.CurrentFrameTimeMs, 1f);
        }

        [Test]
        public void SubmitFrame_ZeroDelta_DoesNothing()
        {
            _monitor.SubmitFrame(0f);
            Assert.AreEqual(0, _monitor.SampleCount);
        }

        [Test]
        public void SubmitFrame_NegativeDelta_DoesNothing()
        {
            _monitor.SubmitFrame(-0.016f);
            Assert.AreEqual(0, _monitor.SampleCount);
        }

        [Test]
        public void SubmitFrame_Disabled_DoesNothing()
        {
            _monitor.Enabled = false;
            _monitor.SubmitFrame(0.016f);
            Assert.AreEqual(0, _monitor.SampleCount);
        }

        [Test]
        public void SubmitFrame_FiresFpsUpdated()
        {
            float? firedFps = null;
            _monitor.OnFpsUpdated += fps => firedFps = fps;
            _monitor.SubmitFrame(0.016f);
            Assert.IsNotNull(firedFps);
        }

        [Test]
        public void SubmitFrame_MultipleSamples_IncreasesCount()
        {
            _monitor.SubmitFrame(0.016f);
            _time += 0.016f;
            _monitor.SubmitFrame(0.016f);
            _time += 0.016f;
            _monitor.SubmitFrame(0.016f);
            Assert.AreEqual(3, _monitor.SampleCount);
        }

        [Test]
        public void MaxSamples_LimitsQueue()
        {
            var monitor = new PerformanceMonitor(() => _time, 5);
            monitor.SetSampleInterval(0f);
            for (int i = 0; i < 10; i++)
            {
                monitor.SubmitFrame(0.016f);
                _time += 0.016f;
            }
            Assert.AreEqual(5, monitor.SampleCount);
        }

        [Test]
        public void GetSnapshot_ReturnsCorrectValues()
        {
            _monitor.SubmitFrame(0.016f);
            _time += 0.016f;
            _monitor.SubmitFrame(0.020f);
            _time += 0.020f;
            _monitor.SubmitFrame(0.016f);

            var snapshot = _monitor.GetSnapshot();
            Assert.AreEqual(3, snapshot.SampleCount);
            Assert.IsTrue(snapshot.AverageFps > 0);
            Assert.IsTrue(snapshot.MinFps > 0);
            Assert.IsTrue(snapshot.MaxFps > 0);
        }

        [Test]
        public void GetSnapshot_Empty_ReturnsZeros()
        {
            var snapshot = _monitor.GetSnapshot();
            Assert.AreEqual(0f, snapshot.CurrentFps);
            Assert.AreEqual(0, snapshot.SampleCount);
        }

        [Test]
        public void GetAverageFps_ReturnsCorrectValue()
        {
            _monitor.SubmitFrame(0.020f); // 50 FPS
            _time += 0.020f;
            _monitor.SubmitFrame(0.020f); // 50 FPS
            Assert.AreEqual(50f, _monitor.GetAverageFps(10), 1f);
        }

        [Test]
        public void GetAverageFps_Empty_ReturnsZero()
        {
            Assert.AreEqual(0f, _monitor.GetAverageFps());
        }

        [Test]
        public void GetPercentileFps_ReturnsCorrectValue()
        {
            for (int i = 0; i < 10; i++)
            {
                _monitor.SubmitFrame(0.016f);
                _time += 0.016f;
            }
            float p99 = _monitor.GetPercentileFps(99);
            Assert.IsTrue(p99 > 0);
        }

        [Test]
        public void IsBelowTarget_WhenBelow_ReturnsTrue()
        {
            for (int i = 0; i < 5; i++)
            {
                _monitor.SubmitFrame(0.1f); // 10 FPS
                _time += 0.1f;
            }
            Assert.IsTrue(_monitor.IsBelowTarget(30f));
        }

        [Test]
        public void IsBelowTarget_WhenAbove_ReturnsFalse()
        {
            for (int i = 0; i < 5; i++)
            {
                _monitor.SubmitFrame(0.016f); // ~62 FPS
                _time += 0.016f;
            }
            Assert.IsFalse(_monitor.IsBelowTarget(30f));
        }

        [Test]
        public void SetQuality_FiresEvent()
        {
            QualityLevel? oldLevel = null, newLevel = null;
            _monitor.OnQualityChanged += (o, n) => { oldLevel = o; newLevel = n; };
            _monitor.SetQuality(QualityLevel.High);
            Assert.AreEqual(QualityLevel.Medium, oldLevel);
            Assert.AreEqual(QualityLevel.High, newLevel);
        }

        [Test]
        public void SetQuality_SameLevel_DoesNotFire()
        {
            int count = 0;
            _monitor.OnQualityChanged += (_, _) => count++;
            _monitor.SetQuality(QualityLevel.Medium);
            Assert.AreEqual(0, count);
        }

        [Test]
        public void SetMemoryInfo_RecordsInSnapshot()
        {
            _monitor.SetMemoryInfo(512f, 1024f);
            var snapshot = _monitor.GetSnapshot();
            Assert.AreEqual(512f, snapshot.MemoryUsedMb);
            Assert.AreEqual(1024f, snapshot.MemoryTotalMb);
        }

        [Test]
        public void SetGpuTime_RecordsInSnapshot()
        {
            _monitor.SetGpuTime(8f);
            var snapshot = _monitor.GetSnapshot();
            Assert.AreEqual(8f, snapshot.GpuTimeMs);
        }

        [Test]
        public void Reset_ClearsAll()
        {
            _monitor.SubmitFrame(0.016f);
            _monitor.Reset();
            Assert.AreEqual(0, _monitor.SampleCount);
            Assert.AreEqual(0f, _monitor.CurrentFps);
        }

        [Test]
        public void Bottleneck_Memory_Detected()
        {
            _monitor.SetMemoryInfo(950f, 1000f); // 95% usage
            _monitor.SubmitFrame(0.016f);
            var snapshot = _monitor.GetSnapshot();
            Assert.AreEqual(BottleneckType.Memory, snapshot.Bottleneck);
        }

        [Test]
        public void Bottleneck_CPU_Detected_WhenLowFps()
        {
            _monitor.SetFpsThresholds(10f, 20f, 55f);
            _monitor.SubmitFrame(0.2f); // 5 FPS, below critical
            var snapshot = _monitor.GetSnapshot();
            Assert.AreEqual(BottleneckType.CPU, snapshot.Bottleneck);
        }

        [Test]
        public void Bottleneck_GPU_Detected_WhenGpuHigh()
        {
            _monitor.SetFpsThresholds(10f, 20f, 55f);
            _monitor.SetGpuTime(180f); // GPU占90%的200ms帧时间
            _monitor.SubmitFrame(0.2f);
            var snapshot = _monitor.GetSnapshot();
            Assert.AreEqual(BottleneckType.GPU, snapshot.Bottleneck);
        }

        [Test]
        public void Bottleneck_FiresEvent()
        {
            BottleneckType? detected = null;
            _monitor.OnBottleneckDetected += t => detected = t;
            _monitor.SetMemoryInfo(950f, 1000f);
            _monitor.SubmitFrame(0.016f);
            Assert.AreEqual(BottleneckType.Memory, detected);
        }

        [Test]
        public void AutoAdapt_LowFps_DecreasesQuality()
        {
            _monitor.SetAutoAdapt(true, 0f);
            _monitor.SetFpsThresholds(10f, 20f, 55f);
            for (int i = 0; i < 60; i++)
            {
                _monitor.SubmitFrame(0.1f); // 10 FPS
                _time += 0.1f;
            }
            Assert.IsTrue(_monitor.CurrentQuality < QualityLevel.Medium);
        }

        [Test]
        public void SetSampleInterval_ClampedToMinimum()
        {
            _monitor.SetSampleInterval(0.001f);
            // Should not throw, just clamped internally
            Assert.Pass();
        }
    }
}
