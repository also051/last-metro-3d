// ============================================================================
// PerformanceMonitor — 性能监控系统
// FPS追踪、内存监控、帧时间分析、瓶颈检测
// ============================================================================

using System;
using System.Collections.Generic;

namespace LastMetro.Core
{
    /// <summary>性能质量等级</summary>
    public enum QualityLevel
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Ultra = 3
    }

    /// <summary>性能瓶颈类型</summary>
    public enum BottleneckType
    {
        None,
        CPU,        // CPU瓶颈（帧时间高但GPU低）
        GPU,        // GPU瓶颈
        Memory,     // 内存不足
        Thermal     // 过热降频
    }

    /// <summary>帧时间样本</summary>
    public struct FrameSample
    {
        public float FrameTimeMs;
        public float Fps;
        public float Timestamp;

        public FrameSample(float frameTimeMs, float fps, float timestamp)
        {
            FrameTimeMs = frameTimeMs;
            Fps = fps;
            Timestamp = timestamp;
        }
    }

    /// <summary>性能快照</summary>
    public struct PerformanceSnapshot
    {
        public float CurrentFps;
        public float AverageFps;
        public float MinFps;
        public float MaxFps;
        public float FrameTimeMs;
        public float AverageFrameTimeMs;
        public float GpuTimeMs;
        public float MemoryUsedMb;
        public float MemoryTotalMb;
        public BottleneckType Bottleneck;
        public QualityLevel RecommendedQuality;
        public int SampleCount;
    }

    /// <summary>性能监控器</summary>
    public sealed class PerformanceMonitor
    {
        private readonly Queue<FrameSample> _samples = new Queue<FrameSample>();
        private readonly Func<float> _getTime;
        private readonly int _maxSamples;
        private float _currentFps;
        private float _currentFrameTimeMs;
        private float _gpuTimeMs;
        private float _memoryUsedMb;
        private float _memoryTotalMb;
        private float _lastSampleTime;
        private float _sampleInterval = 0.1f; // 100ms采样间隔
        private QualityLevel _currentQuality = QualityLevel.Medium;
        private BottleneckType _detectedBottleneck = BottleneckType.None;
        private bool _enabled = true;

        // FPS阈值
        private float _fpsLowThreshold = 20f;
        private float _fpsHighThreshold = 55f;
        private float _fpsCriticalThreshold = 10f;

        // 自适应质量
        private bool _autoAdaptEnabled;
        private float _adaptCooldown = 5f;
        private float _lastAdaptTime;

        public event Action<float> OnFpsUpdated;
        public event Action<PerformanceSnapshot> OnSnapshotTaken;
        public event Action<QualityLevel, QualityLevel> OnQualityChanged;
        public event Action<BottleneckType> OnBottleneckDetected;

        public bool Enabled
        {
            get => _enabled;
            set => _enabled = value;
        }

        public float CurrentFps => _currentFps;
        public float CurrentFrameTimeMs => _currentFrameTimeMs;
        public QualityLevel CurrentQuality => _currentQuality;
        public BottleneckType DetectedBottleneck => _detectedBottleneck;
        public int SampleCount => _samples.Count;

        public PerformanceMonitor(Func<float> getTime, int maxSamples = 300)
        {
            _getTime = getTime ?? throw new ArgumentNullException(nameof(getTime));
            _maxSamples = maxSamples;
        }

        // ---- 配置 ----

        /// <summary>设置采样间隔</summary>
        public void SetSampleInterval(float seconds)
        {
            _sampleInterval = Math.Max(0f, seconds);
        }

        /// <summary>设置FPS阈值</summary>
        public void SetFpsThresholds(float critical, float low, float high)
        {
            _fpsCriticalThreshold = critical;
            _fpsLowThreshold = low;
            _fpsHighThreshold = high;
        }

        /// <summary>启用自适应质量</summary>
        public void SetAutoAdapt(bool enabled, float cooldown = 5f)
        {
            _autoAdaptEnabled = enabled;
            _adaptCooldown = Math.Max(1f, cooldown);
        }

        // ---- 数据输入 ----

        /// <summary>提交帧数据（每帧调用）</summary>
        public void SubmitFrame(float deltaTime)
        {
            if (!_enabled || deltaTime <= 0f) return;

            float now = _getTime();
            _currentFrameTimeMs = deltaTime * 1000f;
            _currentFps = 1f / deltaTime;

            // 采样节流
            if (now - _lastSampleTime >= _sampleInterval)
            {
                _lastSampleTime = now;
                var sample = new FrameSample(_currentFrameTimeMs, _currentFps, now);

                _samples.Enqueue(sample);
                while (_samples.Count > _maxSamples)
                    _samples.Dequeue();

                OnFpsUpdated?.Invoke(_currentFps);

                // 检测瓶颈
                DetectBottleneck();

                // 自适应质量
                if (_autoAdaptEnabled)
                    TryAdaptQuality();
            }
        }

        /// <summary>设置GPU帧时间（可选，由渲染管线提供）</summary>
        public void SetGpuTime(float gpuTimeMs)
        {
            _gpuTimeMs = gpuTimeMs;
        }

        /// <summary>设置内存信息（可选）</summary>
        public void SetMemoryInfo(float usedMb, float totalMb)
        {
            _memoryUsedMb = usedMb;
            _memoryTotalMb = totalMb;
        }

        // ---- 查询 ----

        /// <summary>获取性能快照</summary>
        public PerformanceSnapshot GetSnapshot()
        {
            float avgFps = 0f, minFps = float.MaxValue, maxFps = 0f, avgFrameTime = 0f;
            int count = 0;

            foreach (var sample in _samples)
            {
                avgFps += sample.Fps;
                avgFrameTime += sample.FrameTimeMs;
                if (sample.Fps < minFps) minFps = sample.Fps;
                if (sample.Fps > maxFps) maxFps = sample.Fps;
                count++;
            }

            if (count > 0)
            {
                avgFps /= count;
                avgFrameTime /= count;
            }
            else
            {
                minFps = 0f;
            }

            return new PerformanceSnapshot
            {
                CurrentFps = _currentFps,
                AverageFps = avgFps,
                MinFps = minFps,
                MaxFps = maxFps,
                FrameTimeMs = _currentFrameTimeMs,
                AverageFrameTimeMs = avgFrameTime,
                GpuTimeMs = _gpuTimeMs,
                MemoryUsedMb = _memoryUsedMb,
                MemoryTotalMb = _memoryTotalMb,
                Bottleneck = _detectedBottleneck,
                RecommendedQuality = GetRecommendedQuality(),
                SampleCount = count
            };
        }

        /// <summary>获取最近N帧的平均FPS</summary>
        public float GetAverageFps(int frameCount = 60)
        {
            if (_samples.Count == 0) return 0f;

            float sum = 0f;
            int count = 0;
            int skip = Math.Max(0, _samples.Count - frameCount);
            int i = 0;

            foreach (var sample in _samples)
            {
                if (i++ < skip) continue;
                sum += sample.Fps;
                count++;
            }

            return count > 0 ? sum / count : 0f;
        }

        /// <summary>获取百分位FPS</summary>
        public float GetPercentileFps(float percentile)
        {
            if (_samples.Count == 0) return 0f;

            var sorted = new List<float>();
            foreach (var sample in _samples)
                sorted.Add(sample.Fps);
            sorted.Sort();

            int index = (int)(sorted.Count * Math.Max(0f, Math.Min(1f, percentile / 100f)));
            index = Math.Min(index, sorted.Count - 1);
            return sorted[index];
        }

        /// <summary>是否低于目标FPS</summary>
        public bool IsBelowTarget(float targetFps = 30f)
        {
            return GetAverageFps(30) < targetFps;
        }

        /// <summary>设置当前质量等级</summary>
        public void SetQuality(QualityLevel level)
        {
            if (_currentQuality == level) return;
            var old = _currentQuality;
            _currentQuality = level;
            OnQualityChanged?.Invoke(old, level);
        }

        // ---- 内部 ----

        private void DetectBottleneck()
        {
            var newBottleneck = BottleneckType.None;

            if (_memoryUsedMb > 0 && _memoryTotalMb > 0)
            {
                float memoryUsage = _memoryUsedMb / _memoryTotalMb;
                if (memoryUsage > 0.9f)
                    newBottleneck = BottleneckType.Memory;
            }

            if (newBottleneck == BottleneckType.None)
            {
                if (_currentFps < _fpsCriticalThreshold)
                {
                    if (_gpuTimeMs > 0 && _currentFrameTimeMs > 0)
                    {
                        float gpuRatio = _gpuTimeMs / _currentFrameTimeMs;
                        newBottleneck = gpuRatio > 0.7f ? BottleneckType.GPU : BottleneckType.CPU;
                    }
                    else
                    {
                        newBottleneck = BottleneckType.CPU;
                    }
                }
            }

            if (newBottleneck != _detectedBottleneck)
            {
                _detectedBottleneck = newBottleneck;
                if (newBottleneck != BottleneckType.None)
                    OnBottleneckDetected?.Invoke(newBottleneck);
            }
        }

        private void TryAdaptQuality()
        {
            float now = _getTime();
            if (now - _lastAdaptTime < _adaptCooldown) return;

            float avgFps = GetAverageFps(60);
            var recommended = GetRecommendedQuality();

            if (recommended != _currentQuality)
            {
                // 只在持续低/高FPS时调整
                if (avgFps < _fpsLowThreshold && _currentQuality > QualityLevel.Low)
                {
                    SetQuality(_currentQuality - 1);
                    _lastAdaptTime = now;
                }
                else if (avgFps > _fpsHighThreshold && _currentQuality < QualityLevel.Ultra)
                {
                    SetQuality(_currentQuality + 1);
                    _lastAdaptTime = now;
                }
            }
        }

        private QualityLevel GetRecommendedQuality()
        {
            float avgFps = GetAverageFps(60);
            if (avgFps < _fpsCriticalThreshold) return QualityLevel.Low;
            if (avgFps < _fpsLowThreshold) return QualityLevel.Low;
            if (avgFps < 30f) return QualityLevel.Medium;
            if (avgFps < _fpsHighThreshold) return QualityLevel.High;
            return QualityLevel.Ultra;
        }

        /// <summary>清除所有采样数据</summary>
        public void Reset()
        {
            _samples.Clear();
            _currentFps = 0f;
            _currentFrameTimeMs = 0f;
            _gpuTimeMs = 0f;
            _detectedBottleneck = BottleneckType.None;
        }
    }
}
