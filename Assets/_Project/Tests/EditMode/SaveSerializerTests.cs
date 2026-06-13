// ============================================================================
// SaveSerializerTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for SaveSerializer (ADR-0002 serialization layer).
// Covers: TC-01 through TC-08 per story-001-save-serializer.md
// Run via Unity Test Runner (EditMode).
// ============================================================================

using System;
using NUnit.Framework;
using LastMetro.Foundation;

namespace LastMetro.Tests
{
    // ----------------------------------------------------------------
    // Test data classes used across SaveSerializer tests.
    // ----------------------------------------------------------------

    [Serializable]
    public class TestSaveData
    {
        public int PlayerLevel { get; set; }
        public float CurrentSanity { get; set; }
        public string PlayerName { get; set; }
        public bool HasKey { get; set; }
        public int[] VisitedStations { get; set; }
        public NestedData Progress { get; set; }
    }

    [Serializable]
    public class NestedData
    {
        public int Score { get; set; }
        public string Rank { get; set; }
    }

    [Serializable]
    public class DefaultValuesData
    {
        public int Score { get; set; }
        public bool IsActive { get; set; }
        public float Multiplier { get; set; }
    }

    [TestFixture]
    public class SaveSerializerTests
    {
        // ----------------------------------------------------------------
        // TC-01: Serialize → Deserialize round-trip preserves all fields
        // ----------------------------------------------------------------

        [Test]
        public void Serialize_Deserialize_RoundTrip_PreservesAllFields()
        {
            var original = new TestSaveData
            {
                PlayerLevel = 42,
                CurrentSanity = 73.5f,
                PlayerName = "地铁旅人",
                HasKey = true,
                VisitedStations = new[] { 1, 3, 7 },
                Progress = new NestedData { Score = 9999, Rank = "S" }
            };

            string json = SaveSerializer.Serialize(original);
            var restored = SaveSerializer.Deserialize<TestSaveData>(json);

            Assert.AreEqual(original.PlayerLevel, restored.PlayerLevel);
            Assert.AreEqual(original.CurrentSanity, restored.CurrentSanity, 0.001f);
            Assert.AreEqual(original.PlayerName, restored.PlayerName);
            Assert.AreEqual(original.HasKey, restored.HasKey);
            Assert.AreEqual(original.VisitedStations.Length, restored.VisitedStations.Length);
            Assert.AreEqual(original.Progress.Score, restored.Progress.Score);
            Assert.AreEqual(original.Progress.Rank, restored.Progress.Rank);
        }

        // ----------------------------------------------------------------
        // TC-02: NullValueHandling — null fields omitted from JSON
        // ----------------------------------------------------------------

        [Test]
        public void Serialize_NullField_OmittedFromJson()
        {
            var data = new TestSaveData
            {
                PlayerLevel = 1,
                PlayerName = null,
                Progress = null
            };

            string json = SaveSerializer.Serialize(data);

            Assert.IsFalse(json.Contains("playerName"),
                "Null field 'playerName' should not appear in JSON");
            Assert.IsFalse(json.Contains("progress"),
                "Null field 'progress' should not appear in JSON");
        }

        // ----------------------------------------------------------------
        // TC-03: TryDeserialize with invalid JSON returns false
        // ----------------------------------------------------------------

        [Test]
        public void TryDeserialize_InvalidJson_ReturnsFalse()
        {
            bool result = SaveSerializer.TryDeserialize<TestSaveData>(
                "{ invalid json !!! }", out var data);

            Assert.IsFalse(result, "TryDeserialize should return false for invalid JSON");
            Assert.IsNull(data, "Data should be null on failure");
        }

        // ----------------------------------------------------------------
        // TC-04: CamelCase key verification
        // ----------------------------------------------------------------

        [Test]
        public void Serialize_ProducesCamelCaseKeys()
        {
            var data = new TestSaveData
            {
                PlayerLevel = 10,
                CurrentSanity = 50f,
                PlayerName = "Test"
            };

            string json = SaveSerializer.Serialize(data);

            Assert.IsTrue(json.Contains("playerLevel"),
                "JSON should use camelCase 'playerLevel', not PascalCase");
            Assert.IsTrue(json.Contains("currentSanity"),
                "JSON should use camelCase 'currentSanity'");
            Assert.IsTrue(json.Contains("playerName"),
                "JSON should use camelCase 'playerName'");
            Assert.IsFalse(json.Contains("PlayerLevel"),
                "JSON should NOT contain PascalCase 'PlayerLevel'");
        }

        // ----------------------------------------------------------------
        // TC-05: DefaultValueHandling — default values ARE written to JSON
        // ----------------------------------------------------------------

        [Test]
        public void Serialize_DefaultValues_IncludedInJson()
        {
            var data = new DefaultValuesData(); // all defaults: 0, false, 0f

            string json = SaveSerializer.Serialize(data);

            Assert.IsTrue(json.Contains("score"),
                "Default int field 'score' should appear in JSON");
            Assert.IsTrue(json.Contains("isActive"),
                "Default bool field 'isActive' should appear in JSON");
            Assert.IsTrue(json.Contains("multiplier"),
                "Default float field 'multiplier' should appear in JSON");
        }

        // ----------------------------------------------------------------
        // TC-06: Empty object serialization — all defaults
        // ----------------------------------------------------------------

        [Test]
        public void Serialize_EmptyObject_ProducesValidJson()
        {
            var data = new TestSaveData();

            string json = SaveSerializer.Serialize(data);
            var restored = SaveSerializer.Deserialize<TestSaveData>(json);

            Assert.IsNotNull(restored);
            Assert.AreEqual(0, restored.PlayerLevel);
            Assert.AreEqual(0f, restored.CurrentSanity, 0.001f);
            Assert.IsFalse(restored.HasKey);
        }

        // ----------------------------------------------------------------
        // TC-07: Nested object serialization — recursive correctness
        // ----------------------------------------------------------------

        [Test]
        public void Serialize_NestedObject_RoundTripCorrect()
        {
            var data = new TestSaveData
            {
                PlayerLevel = 5,
                Progress = new NestedData { Score = 12345, Rank = "A" }
            };

            string json = SaveSerializer.Serialize(data);
            var restored = SaveSerializer.Deserialize<TestSaveData>(json);

            Assert.IsNotNull(restored.Progress);
            Assert.AreEqual(12345, restored.Progress.Score);
            Assert.AreEqual("A", restored.Progress.Rank);
        }

        // ----------------------------------------------------------------
        // TC-08: TryDeserialize with empty/null string returns false
        // ----------------------------------------------------------------

        [Test]
        public void TryDeserialize_EmptyString_ReturnsFalse()
        {
            TestSaveData data;
            Assert.IsFalse(SaveSerializer.TryDeserialize("", out data));
            Assert.IsFalse(SaveSerializer.TryDeserialize(null, out data));
            Assert.IsFalse(SaveSerializer.TryDeserialize("   ", out data));
        }

        // ----------------------------------------------------------------
        // Additional: TryDeserialize success path
        // ----------------------------------------------------------------

        [Test]
        public void TryDeserialize_ValidJson_ReturnsTrue()
        {
            var original = new TestSaveData { PlayerLevel = 7, PlayerName = "Test" };
            string json = SaveSerializer.Serialize(original);

            bool result = SaveSerializer.TryDeserialize<TestSaveData>(json, out var data);

            Assert.IsTrue(result);
            Assert.IsNotNull(data);
            Assert.AreEqual(7, data.PlayerLevel);
        }

        // ----------------------------------------------------------------
        // Additional: JSON is indented (Formatting.Indented)
        // ----------------------------------------------------------------

        [Test]
        public void Serialize_OutputIsIndented()
        {
            var data = new TestSaveData { PlayerLevel = 1 };
            string json = SaveSerializer.Serialize(data);

            Assert.IsTrue(json.Contains("\n"),
                "JSON should be indented (contains newlines)");
        }
    }
}
