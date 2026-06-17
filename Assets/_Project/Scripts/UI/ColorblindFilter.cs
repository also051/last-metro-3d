// ============================================================================
// ColorblindFilter — 色盲模式滤镜
// 提供色觉障碍模拟和校正矩阵
// ============================================================================

using System;

namespace LastMetro.UI
{
    /// <summary>色盲类型</summary>
    public enum ColorblindType
    {
        None = 0,
        Protanopia = 1,     // 红色盲
        Deuteranopia = 2,   // 绿色盲
        Tritanopia = 3,     // 蓝色盲
        Protanomaly = 4,    // 红色弱
        Deuteranomaly = 5,  // 绿色弱
        Tritanomaly = 6     // 蓝色弱
    }

    /// <summary>颜色校正矩阵 (3x3)</summary>
    public struct ColorMatrix : IEquatable<ColorMatrix>
    {
        public float M00, M01, M02;
        public float M10, M11, M12;
        public float M20, M21, M22;

        public ColorMatrix(
            float m00, float m01, float m02,
            float m10, float m11, float m12,
            float m20, float m21, float m22)
        {
            M00 = m00; M01 = m01; M02 = m02;
            M10 = m10; M11 = m11; M12 = m12;
            M20 = m20; M21 = m21; M22 = m22;
        }

        /// <summary>应用矩阵到颜色 (r,g,b 0-1)</summary>
        public (float r, float g, float b) Apply(float r, float g, float b)
        {
            return (
                Clamp(M00 * r + M01 * g + M02 * b),
                Clamp(M10 * r + M11 * g + M12 * b),
                Clamp(M20 * r + M21 * g + M22 * b)
            );
        }

        /// <summary>插值到目标矩阵</summary>
        public ColorMatrix Lerp(ColorMatrix target, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return new ColorMatrix(
                M00 + (target.M00 - M00) * t, M01 + (target.M01 - M01) * t, M02 + (target.M02 - M02) * t,
                M10 + (target.M10 - M10) * t, M11 + (target.M11 - M11) * t, M12 + (target.M12 - M12) * t,
                M20 + (target.M20 - M20) * t, M21 + (target.M21 - M21) * t, M22 + (target.M22 - M22) * t
            );
        }

        public bool Equals(ColorMatrix other)
        {
            return M00 == other.M00 && M01 == other.M01 && M02 == other.M02 &&
                   M10 == other.M10 && M11 == other.M11 && M12 == other.M12 &&
                   M20 == other.M20 && M21 == other.M21 && M22 == other.M22;
        }

        public override bool Equals(object obj) => obj is ColorMatrix m && Equals(m);
        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + M00.GetHashCode();
                hash = hash * 31 + M11.GetHashCode();
                hash = hash * 31 + M22.GetHashCode();
                return hash;
            }
        }

        public static ColorMatrix Identity => new ColorMatrix(
            1, 0, 0,
            0, 1, 0,
            0, 0, 1
        );

        private static float Clamp(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }

    /// <summary>色盲滤镜管理器</summary>
    public sealed class ColorblindFilter
    {
        private ColorblindType _currentType = ColorblindType.None;
        private float _intensity = 1f;
        private ColorMatrix _currentMatrix = ColorMatrix.Identity;

        public event Action<ColorblindType> OnTypeChanged;
        public event Action<float> OnIntensityChanged;
        public event Action<ColorMatrix> OnMatrixChanged;

        public ColorblindType CurrentType
        {
            get => _currentType;
            set
            {
                if (_currentType == value) return;
                _currentType = value;
                RecalculateMatrix();
                OnTypeChanged?.Invoke(_currentType);
            }
        }

        /// <summary>滤镜强度 0-1</summary>
        public float Intensity
        {
            get => _intensity;
            set
            {
                float clamped = Math.Max(0f, Math.Min(1f, value));
                if (_intensity == clamped) return;
                _intensity = clamped;
                RecalculateMatrix();
                OnIntensityChanged?.Invoke(_intensity);
            }
        }

        public ColorMatrix CurrentMatrix => _currentMatrix;

        /// <summary>获取指定类型的校正矩阵</summary>
        public static ColorMatrix GetMatrixForType(ColorblindType type)
        {
            return type switch
            {
                // 模拟矩阵（Daltonization算法）
                ColorblindType.Protanopia => new ColorMatrix(
                    0.567f, 0.433f, 0f,
                    0.558f, 0.442f, 0f,
                    0f, 0.242f, 0.758f),
                ColorblindType.Deuteranopia => new ColorMatrix(
                    0.625f, 0.375f, 0f,
                    0.7f, 0.3f, 0f,
                    0f, 0.3f, 0.7f),
                ColorblindType.Tritanopia => new ColorMatrix(
                    0.95f, 0.05f, 0f,
                    0f, 0.433f, 0.567f,
                    0f, 0.475f, 0.525f),
                ColorblindType.Protanomaly => new ColorMatrix(
                    0.817f, 0.183f, 0f,
                    0.333f, 0.667f, 0f,
                    0f, 0.125f, 0.875f),
                ColorblindType.Deuteranomaly => new ColorMatrix(
                    0.8f, 0.2f, 0f,
                    0.258f, 0.742f, 0f,
                    0f, 0.142f, 0.858f),
                ColorblindType.Tritanomaly => new ColorMatrix(
                    0.967f, 0.033f, 0f,
                    0f, 0.733f, 0.267f,
                    0f, 0.183f, 0.817f),
                _ => ColorMatrix.Identity
            };
        }

        /// <summary>应用滤镜到颜色</summary>
        public (float r, float g, float b) ApplyFilter(float r, float g, float b)
        {
            return _currentMatrix.Apply(r, g, b);
        }

        private void RecalculateMatrix()
        {
            ColorMatrix target = GetMatrixForType(_currentType);
            _currentMatrix = ColorMatrix.Identity.Lerp(target, _intensity);
            OnMatrixChanged?.Invoke(_currentMatrix);
        }
    }
}
