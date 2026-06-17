// ============================================================================
// StationValidatorTests — 站点验证器测试
// ============================================================================

using NUnit.Framework;
using LastMetro.Station;

namespace LastMetro.Tests.EditMode
{
    [TestFixture]
    public sealed class StationValidatorTests
    {
        private RoomTemplateRegistry _registry;
        private FloorGenerator _generator;
        private StationValidator _validator;

        [SetUp]
        public void SetUp()
        {
            _registry = new RoomTemplateRegistry();
            _registry.Register(new RoomTemplate("corridor") { Type = RoomType.Corridor, Weight = 1f });
            _registry.Register(new RoomTemplate("platform") { Type = RoomType.Platform, Weight = 1f });
            _registry.Register(new RoomTemplate("exit") { Type = RoomType.Exit, Weight = 1f });
            _registry.Register(new RoomTemplate("service") { Type = RoomType.Service, Weight = 1f });
            _generator = new FloorGenerator(_registry);
            _validator = new StationValidator();
        }

        private MultiFloorLayout GenerateValidLayout(int seed = 42)
        {
            var config = FloorGenerationConfig.Default;
            config.Seed = seed;
            config.FloorCount = 2;
            config.RoomsPerFloorMin = 4;
            config.RoomsPerFloorMax = 6;
            return _generator.Generate(config);
        }

        [Test]
        public void Validate_ValidLayout_NoErrors()
        {
            var layout = GenerateValidLayout();
            var result = _validator.Validate(layout);
            string details = "";
            for (int i = 0; i < result.Issues.Count; i++)
                details += result.Issues[i].ToString() + "\n";
            Assert.IsTrue(result.IsValid, $"Issues:\n{details}");
        }

        [Test]
        public void Validate_Null_HasError()
        {
            var result = _validator.Validate(null);
            Assert.IsFalse(result.IsValid);
        }

        [Test]
        public void Validate_Null_HasErrorMessage()
        {
            var result = _validator.Validate(null);
            Assert.IsTrue(result.Issues.Count > 0);
            Assert.AreEqual(ValidationSeverity.Error, result.Issues[0].Severity);
        }

        [Test]
        public void Validate_EmptyLayout_HasError()
        {
            var layout = new MultiFloorLayout { FloorCount = 2 };
            var result = _validator.Validate(layout);
            Assert.IsFalse(result.IsValid);
        }

        [Test]
        public void Validate_MismatchedFloorCount_HasWarning()
        {
            var layout = new MultiFloorLayout { FloorCount = 5 };
            layout.Floors.Add(new FloorData { FloorIndex = 0 });
            var result = _validator.Validate(layout);
            bool hasWarning = false;
            for (int i = 0; i < result.Issues.Count; i++)
            {
                if (result.Issues[i].Severity == ValidationSeverity.Warning)
                    hasWarning = true;
            }
            Assert.IsTrue(hasWarning);
        }

        [Test]
        public void Validate_MissingGlobalStart_HasError()
        {
            var layout = GenerateValidLayout();
            layout.GlobalStartRoomId = -1;
            var result = _validator.Validate(layout);
            Assert.IsFalse(result.IsValid);
        }

        [Test]
        public void Validate_MissingGlobalExit_HasError()
        {
            var layout = GenerateValidLayout();
            layout.GlobalExitRoomId = -1;
            var result = _validator.Validate(layout);
            Assert.IsFalse(result.IsValid);
        }

        [Test]
        public void ValidateFloor_ValidFloor_NoErrors()
        {
            var layout = GenerateValidLayout();
            var result = _validator.ValidateFloor(layout.Floors[0]);
            string details = "";
            for (int i = 0; i < result.Issues.Count; i++)
                details += result.Issues[i].ToString() + "\n";
            Assert.IsTrue(result.IsValid, $"Floor 0 issues:\n{details}");
        }

        [Test]
        public void ValidateFloor_NullFloor_HasError()
        {
            var result = _validator.ValidateFloor(null);
            Assert.IsFalse(result.IsValid);
        }

        [Test]
        public void ValidateFloor_EmptyRooms_HasError()
        {
            var floor = new FloorData { FloorIndex = 0, Rooms = new System.Collections.Generic.List<RoomInstance>() };
            var result = _validator.ValidateFloor(floor);
            Assert.IsFalse(result.IsValid);
        }

        [Test]
        public void Validate_ResultHasCorrectCounts()
        {
            var layout = GenerateValidLayout();
            var result = _validator.Validate(layout);
            string errors = "";
            for (int i = 0; i < result.Issues.Count; i++)
            {
                if (result.Issues[i].Severity == ValidationSeverity.Error)
                    errors += result.Issues[i].ToString() + "; ";
            }
            Assert.AreEqual(0, result.ErrorCount, $"Unexpected errors: {errors}");
            Assert.AreEqual(result.HasWarnings, result.WarningCount > 0);
        }

        [Test]
        public void Validate_DuplicateRoomId_HasError()
        {
            var layout = new MultiFloorLayout { FloorCount = 1 };
            var floor = new FloorData { FloorIndex = 0, EntranceRoomId = 0, ExitRoomId = 1 };
            floor.Rooms.Add(new RoomInstance(0) { Type = RoomType.Platform, IsStartRoom = true, GridX = 0, GridY = 0 });
            floor.Rooms.Add(new RoomInstance(0) { Type = RoomType.Exit, IsExitRoom = true, GridX = 1, GridY = 0 }); // duplicate ID
            layout.Floors.Add(floor);
            layout.GlobalStartRoomId = 0;
            layout.GlobalExitRoomId = 0;

            var result = _validator.Validate(layout);
            Assert.IsFalse(result.IsValid);
        }

        [Test]
        public void ValidationIssue_HasCorrectData()
        {
            var issue = new ValidationIssue(ValidationSeverity.Warning, "test message", "ctx");
            Assert.AreEqual(ValidationSeverity.Warning, issue.Severity);
            Assert.AreEqual("test message", issue.Message);
            Assert.AreEqual("ctx", issue.Context);
        }

        [Test]
        public void ValidationResult_DefaultIsValid()
        {
            var result = new ValidationResult
            {
                Issues = new System.Collections.Generic.List<ValidationIssue>()
            };
            Assert.IsTrue(result.IsValid);
        }

        [Test]
        public void Debug_GeneratedLayout_Connected()
        {
            var layout = GenerateValidLayout();
            for (int f = 0; f < layout.Floors.Count; f++)
            {
                var floor = layout.Floors[f];

                // Replicate IsFloorConnected logic here with detailed output
                var floorRoomIds = new System.Collections.Generic.HashSet<int>();
                for (int i = 0; i < floor.Rooms.Count; i++)
                    floorRoomIds.Add(floor.Rooms[i].Id);

                var visited = new System.Collections.Generic.HashSet<int>();
                var queue = new System.Collections.Generic.Queue<int>();
                visited.Add(floor.Rooms[0].Id);
                queue.Enqueue(floor.Rooms[0].Id);

                while (queue.Count > 0)
                {
                    int current = queue.Dequeue();
                    for (int i = 0; i < floor.Rooms.Count; i++)
                    {
                        if (floor.Rooms[i].Id == current)
                        {
                            var room = floor.Rooms[i];
                            for (int j = 0; j < room.ConnectedRoomIds.Length; j++)
                            {
                                int n = room.ConnectedRoomIds[j];
                                if (floorRoomIds.Contains(n) && visited.Add(n))
                                    queue.Enqueue(n);
                            }
                            break;
                        }
                    }
                }

                // Build detail string showing which rooms are connected
                string detail = $"Floor {f}: visited={visited.Count}/{floor.Rooms.Count} floorIds=[{string.Join(",", floorRoomIds)}]. ";
                for (int i = 0; i < floor.Rooms.Count; i++)
                {
                    var r = floor.Rooms[i];
                    string conn = r.ConnectedRoomIds != null ? string.Join(",", r.ConnectedRoomIds) : "null";
                    detail += $"R{r.Id}({r.GridX},{r.GridY})[{conn}] ";
                }
                Assert.AreEqual(floor.Rooms.Count, visited.Count, detail);
            }
        }
    }
}
