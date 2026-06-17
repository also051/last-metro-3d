// ============================================================================
// ColorblindFilterTests — 色盲滤镜测试
// ============================================================================

using NUnit.Framework;
using LastMetro.UI;

namespace LastMetro.Tests.EditMode
{
    [TestFixture]
    public sealed class ColorblindFilterTests
    {
        private ColorblindFilter _filter;

        [SetUp]
        public void SetUp()
        {
            _filter = new ColorblindFilter();
        }

        [Test]
        public void DefaultType_IsNone()
        {
            Assert.AreEqual(ColorblindType.None, _filter.CurrentType);
        }

        [Test]
        public void DefaultIntensity_IsOne()
        {
            Assert.AreEqual(1f, _filter.Intensity);
        }

        [Test]
        public void DefaultMatrix_IsIdentity()
        {
            Assert.AreEqual(ColorMatrix.Identity, _filter.CurrentMatrix);
        }

        [Test]
        public void SetType_FiresEvent()
        {
            ColorblindType? received = null;
            _filter.OnTypeChanged += t => received = t;
            _filter.CurrentType = ColorblindType.Protanopia;
            Assert.AreEqual(ColorblindType.Protanopia, received);
        }

        [Test]
        public void SetSameType_DoesNotFire()
        {
            int count = 0;
            _filter.OnTypeChanged += _ => count++;
            _filter.CurrentType = ColorblindType.None;
            Assert.AreEqual(0, count);
        }

        [Test]
        public void SetIntensity_ClampedZeroToOne()
        {
            _filter.Intensity = 1.5f;
            Assert.AreEqual(1f, _filter.Intensity);
            _filter.Intensity = -0.5f;
            Assert.AreEqual(0f, _filter.Intensity);
        }

        [Test]
        public void SetIntensity_FiresEvent()
        {
            float? received = null;
            _filter.OnIntensityChanged += v => received = v;
            _filter.Intensity = 0.5f;
            Assert.AreEqual(0.5f, received);
        }

        [Test]
        public void ZeroIntensity_MatrixIsIdentity()
        {
            _filter.CurrentType = ColorblindType.Protanopia;
            _filter.Intensity = 0f;
            Assert.AreEqual(ColorMatrix.Identity, _filter.CurrentMatrix);
        }

        [Test]
        public void FullIntensity_MatrixIsTypeMatrix()
        {
            _filter.CurrentType = ColorblindType.Protanopia;
            _filter.Intensity = 1f;
            Assert.AreEqual(ColorblindFilter.GetMatrixForType(ColorblindType.Protanopia), _filter.CurrentMatrix);
        }

        [Test]
        public void ApplyFilter_Identity_ReturnsSameColor()
        {
            var (r, g, b) = _filter.ApplyFilter(0.5f, 0.3f, 0.8f);
            Assert.AreEqual(0.5f, r, 0.001f);
            Assert.AreEqual(0.3f, g, 0.001f);
            Assert.AreEqual(0.8f, b, 0.001f);
        }

        [Test]
        public void ApplyFilter_Protanopia_ChangesRed()
        {
            _filter.CurrentType = ColorblindType.Protanopia;
            _filter.Intensity = 1f;
            var (r, g, b) = _filter.ApplyFilter(1f, 0f, 0f);
            // Protanopia matrix should change pure red
            Assert.That(r, Is.Not.EqualTo(1f).Within(0.01f));
        }

        [Test]
        public void GetMatrixForType_None_ReturnsIdentity()
        {
            Assert.AreEqual(ColorMatrix.Identity, ColorblindFilter.GetMatrixForType(ColorblindType.None));
        }

        [Test]
        public void GetMatrixForType_AllTypes_ReturnValidMatrices()
        {
            foreach (ColorblindType type in System.Enum.GetValues(typeof(ColorblindType)))
            {
                var matrix = ColorblindFilter.GetMatrixForType(type);
                // 确保对角线元素非零
                Assert.AreNotEqual(0f, matrix.M00);
                Assert.AreNotEqual(0f, matrix.M11);
                Assert.AreNotEqual(0f, matrix.M22);
            }
        }

        [Test]
        public void ColorMatrix_Lerp_Halfway()
        {
            var a = ColorMatrix.Identity;
            var b = ColorblindFilter.GetMatrixForType(ColorblindType.Protanopia);
            var mid = a.Lerp(b, 0.5f);
            // 对角线应该在中间
            Assert.AreEqual(0.5f * (1f + 0.567f), mid.M00, 0.01f);
        }

        [Test]
        public void ColorMatrix_Lerp_Clamped()
        {
            var a = ColorMatrix.Identity;
            var b = ColorblindFilter.GetMatrixForType(ColorblindType.Protanopia);
            var over = a.Lerp(b, 2f);
            Assert.AreEqual(b, over);
        }

        [Test]
        public void ColorMatrix_Apply_ClampsOutput()
        {
            var matrix = new ColorMatrix(2f, 0, 0, 0, 2f, 0, 0, 0, 2f);
            var (r, g, b) = matrix.Apply(0.8f, 0.8f, 0.8f);
            Assert.AreEqual(1f, r);
            Assert.AreEqual(1f, g);
            Assert.AreEqual(1f, b);
        }

        [Test]
        public void OnMatrixChanged_FiredOnTypeChange()
        {
            bool fired = false;
            _filter.OnMatrixChanged += _ => fired = true;
            _filter.CurrentType = ColorblindType.Deuteranopia;
            Assert.IsTrue(fired);
        }

        [Test]
        public void OnMatrixChanged_FiredOnIntensityChange()
        {
            _filter.CurrentType = ColorblindType.Protanopia;
            bool fired = false;
            _filter.OnMatrixChanged += _ => fired = true;
            _filter.Intensity = 0.5f;
            Assert.IsTrue(fired);
        }
    }
}
