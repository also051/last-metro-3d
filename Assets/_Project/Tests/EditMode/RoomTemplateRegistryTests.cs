// ============================================================================
// RoomTemplateRegistryTests — 房间模板注册表测试
// ============================================================================

using NUnit.Framework;
using LastMetro.Station;

namespace LastMetro.Tests.EditMode
{
    [TestFixture]
    public sealed class RoomTemplateRegistryTests
    {
        private RoomTemplateRegistry _registry;

        [SetUp]
        public void SetUp()
        {
            _registry = new RoomTemplateRegistry();
        }

        private RoomTemplate CreateTemplate(string id, RoomType type = RoomType.Corridor, float weight = 1f)
        {
            return new RoomTemplate(id) { Type = type, Weight = weight };
        }

        [Test]
        public void Register_IncreasesCount()
        {
            _registry.Register(CreateTemplate("t1"));
            Assert.AreEqual(1, _registry.Count);
        }

        [Test]
        public void Register_CanRetrieve()
        {
            _registry.Register(CreateTemplate("t1"));
            Assert.IsNotNull(_registry.Get("t1"));
        }

        [Test]
        public void Register_Null_DoesNothing()
        {
            _registry.Register(null);
            Assert.AreEqual(0, _registry.Count);
        }

        [Test]
        public void Register_Duplicate_Replaces()
        {
            _registry.Register(CreateTemplate("t1", RoomType.Corridor));
            _registry.Register(CreateTemplate("t1", RoomType.Platform));
            Assert.AreEqual(RoomType.Platform, _registry.Get("t1").Type);
        }

        [Test]
        public void RegisterAll_RegistersMultiple()
        {
            _registry.RegisterAll(new[] { CreateTemplate("t1"), CreateTemplate("t2") });
            Assert.AreEqual(2, _registry.Count);
        }

        [Test]
        public void Unregister_Removes()
        {
            _registry.Register(CreateTemplate("t1"));
            Assert.IsTrue(_registry.Unregister("t1"));
            Assert.IsNull(_registry.Get("t1"));
        }

        [Test]
        public void Unregister_NonExisting_ReturnsFalse()
        {
            Assert.IsFalse(_registry.Unregister("unknown"));
        }

        [Test]
        public void Clear_RemovesAll()
        {
            _registry.Register(CreateTemplate("t1"));
            _registry.Register(CreateTemplate("t2"));
            _registry.Clear();
            Assert.AreEqual(0, _registry.Count);
        }

        [Test]
        public void Get_NonExisting_ReturnsNull()
        {
            Assert.IsNull(_registry.Get("unknown"));
        }

        [Test]
        public void GetByType_FiltersCorrectly()
        {
            _registry.Register(CreateTemplate("t1", RoomType.Corridor));
            _registry.Register(CreateTemplate("t2", RoomType.Platform));
            _registry.Register(CreateTemplate("t3", RoomType.Corridor));
            Assert.AreEqual(2, _registry.GetByType(RoomType.Corridor).Count);
        }

        [Test]
        public void GetByType_Empty_ReturnsEmpty()
        {
            Assert.AreEqual(0, _registry.GetByType(RoomType.Exit).Count);
        }

        [Test]
        public void GetForFloor_RespectsFloorConstraints()
        {
            var t1 = CreateTemplate("t1");
            t1.MinFloor = 0;
            t1.MaxFloor = 2;
            var t2 = CreateTemplate("t2");
            t2.MinFloor = 5;
            t2.MaxFloor = 10;
            _registry.Register(t1);
            _registry.Register(t2);
            Assert.AreEqual(1, _registry.GetForFloor(1).Count);
        }

        [Test]
        public void GetForFloor_WithType_FiltersCorrectly()
        {
            _registry.Register(CreateTemplate("t1", RoomType.Corridor));
            _registry.Register(CreateTemplate("t2", RoomType.Platform));
            Assert.AreEqual(1, _registry.GetForFloor(0, RoomType.Corridor).Count);
        }

        [Test]
        public void GetByTag_FiltersCorrectly()
        {
            var t1 = CreateTemplate("t1");
            t1.Tags = RoomTag.Dark | RoomTag.Claustrophobic;
            var t2 = CreateTemplate("t2");
            t2.Tags = RoomTag.SafeZone;
            _registry.Register(t1);
            _registry.Register(t2);
            Assert.AreEqual(1, _registry.GetByTag(RoomTag.Dark).Count);
        }

        [Test]
        public void SelectRandom_RespectsWeight()
        {
            _registry.Register(CreateTemplate("t1", RoomType.Corridor, 0f));
            _registry.Register(CreateTemplate("t2", RoomType.Corridor, 10f));
            var rng = new System.Random(42);
            var selected = _registry.SelectRandom(rng, RoomType.Corridor, 0);
            Assert.AreEqual("t2", selected.Id);
        }

        [Test]
        public void SelectRandom_NoTemplates_ReturnsNull()
        {
            var rng = new System.Random(42);
            Assert.IsNull(_registry.SelectRandom(rng, RoomType.Exit, 0));
        }

        [Test]
        public void Validate_ValidRegistry_NoIssues()
        {
            _registry.Register(CreateTemplate("t1"));
            Assert.AreEqual(0, _registry.Validate().Count);
        }

        [Test]
        public void Validate_ZeroWeight_ReportsIssue()
        {
            _registry.Register(CreateTemplate("t1", RoomType.Corridor, 0f));
            Assert.IsTrue(_registry.Validate().Count > 0);
        }

        [Test]
        public void Validate_InvalidFloorRange_ReportsIssue()
        {
            var t = CreateTemplate("t1");
            t.MinFloor = 5;
            t.MaxFloor = 2;
            _registry.Register(t);
            Assert.IsTrue(_registry.Validate().Count > 0);
        }
    }
}
