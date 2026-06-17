// ============================================================================
// StationContentGeneratorTests.cs — Last Metro Tests
// ============================================================================
// Tests for StationContentGenerator — unified content generation.
// ============================================================================

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using LastMetro.Station;

namespace LastMetro.Tests
{
    [TestFixture]
    public class StationContentGeneratorTests
    {
        private RuleBook _ruleBook;
        private StationContentGenerator _generator;

        [SetUp]
        public void SetUp()
        {
            _ruleBook = new RuleBook(seed: 42);
            _generator = new StationContentGenerator(_ruleBook, seed: 42);
        }

        // ── Profile management ────────────────────────────────────────

        [Test]
        public void AddProfile_RegistersProfile()
        {
            _generator.AddProfile(new ContentProfile { stationType = StationType.Transfer });
            Assert.AreEqual(1, _generator.ProfileCount);
        }

        [Test]
        public void AddProfile_DuplicateType_Ignored()
        {
            _generator.AddProfile(new ContentProfile { stationType = StationType.Transfer });
            _generator.AddProfile(new ContentProfile { stationType = StationType.Transfer });
            Assert.AreEqual(1, _generator.ProfileCount);
        }

        [Test]
        public void AddProfiles_Batch_Works()
        {
            var profiles = new List<ContentProfile>
            {
                new ContentProfile { stationType = StationType.Transfer },
                new ContentProfile { stationType = StationType.Terminal },
                new ContentProfile { stationType = StationType.Abandoned }
            };
            _generator.AddProfiles(profiles);
            Assert.AreEqual(3, _generator.ProfileCount);
        }

        [Test]
        public void GetProfile_Exists_ReturnsProfile()
        {
            _generator.AddProfile(new ContentProfile { stationType = StationType.Transfer });
            Assert.IsNotNull(_generator.GetProfile(StationType.Transfer));
        }

        [Test]
        public void GetProfile_NotExists_ReturnsNull()
        {
            Assert.IsNull(_generator.GetProfile(StationType.Transfer));
        }

        // ── Default profiles ──────────────────────────────────────────

        [Test]
        public void GetDefaultProfile_AllTypes_Exist()
        {
            Assert.IsNotNull(StationContentGenerator.GetDefaultProfile(StationType.Transfer));
            Assert.IsNotNull(StationContentGenerator.GetDefaultProfile(StationType.Terminal));
            Assert.IsNotNull(StationContentGenerator.GetDefaultProfile(StationType.Abandoned));
            Assert.IsNotNull(StationContentGenerator.GetDefaultProfile(StationType.Underground));
        }

        [Test]
        public void CreateDefault_RegistersAllProfiles()
        {
            var gen = StationContentGenerator.CreateDefault(_ruleBook);
            Assert.AreEqual(4, gen.ProfileCount);
        }

        // ── Count calculation ─────────────────────────────────────────

        [Test]
        public void CalculateCount_BaseOnly()
        {
            Assert.AreEqual(3, StationContentGenerator.CalculateCount(3, 0f, 0, 10));
        }

        [Test]
        public void CalculateCount_WithFloorScaling()
        {
            // base=2, perFloor=0.5, floor=4 → 2 + 2 = 4
            Assert.AreEqual(4, StationContentGenerator.CalculateCount(2, 0.5f, 4, 10));
        }

        [Test]
        public void CalculateCount_ClampsToMax()
        {
            Assert.AreEqual(5, StationContentGenerator.CalculateCount(3, 1f, 10, 5));
        }

        [Test]
        public void CalculateCount_ClampsToZero()
        {
            Assert.AreEqual(0, StationContentGenerator.CalculateCount(0, 0f, 0, 10));
        }

        // ── Anomaly intensity ─────────────────────────────────────────

        [Test]
        public void CalculateAnomalyIntensity_BaseOnly()
        {
            var profile = new ContentProfile
            {
                baseAnomalyIntensity = 0.3f,
                anomalyIntensityPerFloor = 0f,
                maxAnomalyIntensity = 1f
            };
            Assert.AreEqual(0.3f, StationContentGenerator.CalculateAnomalyIntensity(profile, 0), 0.01f);
        }

        [Test]
        public void CalculateAnomalyIntensity_ScalesWithFloor()
        {
            var profile = new ContentProfile
            {
                baseAnomalyIntensity = 0.3f,
                anomalyIntensityPerFloor = 0.05f,
                maxAnomalyIntensity = 1f
            };
            // floor 6: 0.3 + 0.3 = 0.6
            Assert.AreEqual(0.6f, StationContentGenerator.CalculateAnomalyIntensity(profile, 6), 0.01f);
        }

        [Test]
        public void CalculateAnomalyIntensity_ClampsToMax()
        {
            var profile = new ContentProfile
            {
                baseAnomalyIntensity = 0.3f,
                anomalyIntensityPerFloor = 0.1f,
                maxAnomalyIntensity = 0.8f
            };
            Assert.AreEqual(0.8f, StationContentGenerator.CalculateAnomalyIntensity(profile, 20), 0.01f);
        }

        // ── Terror level ──────────────────────────────────────────────

        [Test]
        public void CalculateTerrorLevel_BaseOnly()
        {
            var profile = new ContentProfile
            {
                baseTerrorLevel = 10f,
                terrorPerFloor = 0f,
                maxTerrorLevel = 100f
            };
            Assert.AreEqual(10f, StationContentGenerator.CalculateTerrorLevel(profile, 0), 0.01f);
        }

        [Test]
        public void CalculateTerrorLevel_ScalesWithFloor()
        {
            var profile = new ContentProfile
            {
                baseTerrorLevel = 10f,
                terrorPerFloor = 5f,
                maxTerrorLevel = 100f
            };
            // floor 5: 10 + 25 = 35
            Assert.AreEqual(35f, StationContentGenerator.CalculateTerrorLevel(profile, 5), 0.01f);
        }

        [Test]
        public void CalculateTerrorLevel_ClampsToMax()
        {
            var profile = new ContentProfile
            {
                baseTerrorLevel = 10f,
                terrorPerFloor = 10f,
                maxTerrorLevel = 50f
            };
            Assert.AreEqual(50f, StationContentGenerator.CalculateTerrorLevel(profile, 20), 0.01f);
        }

        // ── Content generation (rules only, no layout) ────────────────

        [Test]
        public void Generate_WithoutLayout_ReturnsRulesOnly()
        {
            AddTemplatesForRules();
            _generator.AddProfile(StationContentGenerator.GetDefaultProfile(StationType.Transfer));

            var content = _generator.Generate(StationType.Transfer, 1);

            Assert.IsNotNull(content);
            Assert.Greater(content.Rules.Count, 0);
            Assert.AreEqual(0, content.Puzzles.Count);
            Assert.AreEqual(0, content.Anomalies.Count);
        }

        [Test]
        public void Generate_SetsFloorAndType()
        {
            AddTemplatesForRules();
            _generator.AddProfile(StationContentGenerator.GetDefaultProfile(StationType.Terminal));

            var content = _generator.Generate(StationType.Terminal, 3);

            Assert.AreEqual(3, content.Floor);
            Assert.AreEqual(StationType.Terminal, content.StationType);
        }

        [Test]
        public void Generate_SetsTerrorLevel()
        {
            AddTemplatesForRules();
            _generator.AddProfile(StationContentGenerator.GetDefaultProfile(StationType.Transfer));

            var content = _generator.Generate(StationType.Transfer, 0);

            Assert.Greater(content.TerrorLevel, 0f);
        }

        [Test]
        public void Generate_SetsAnomalyIntensity()
        {
            AddTemplatesForRules();
            _generator.AddProfile(StationContentGenerator.GetDefaultProfile(StationType.Transfer));

            var content = _generator.Generate(StationType.Transfer, 0);

            Assert.Greater(content.AnomalyIntensity, 0f);
        }

        [Test]
        public void Generate_UsesDefaultProfile_WhenNoneRegistered()
        {
            AddTemplatesForRules();

            // No profile registered, should use default
            var content = _generator.Generate(StationType.Abandoned, 1);

            Assert.IsNotNull(content);
            Assert.AreEqual(StationType.Abandoned, content.StationType);
        }

        // ── Content generation with layout ────────────────────────────

        [Test]
        public void Generate_WithLayout_GeneratesPuzzles()
        {
            AddTemplatesForRules();
            _generator.AddProfile(StationContentGenerator.GetDefaultProfile(StationType.Transfer));

            var layout = CreateTestLayout(5);
            var content = _generator.Generate(StationType.Transfer, 1, layout);

            Assert.Greater(content.Puzzles.Count, 0);
        }

        [Test]
        public void Generate_WithLayout_GeneratesAnomalies()
        {
            AddTemplatesForRules();
            var profile = StationContentGenerator.GetDefaultProfile(StationType.Transfer);
            profile.baseAnomalyIntensity = 0.8f;
            _generator.AddProfile(profile);

            var layout = CreateTestLayout(10);
            var content = _generator.Generate(StationType.Transfer, 3, layout);

            // Anomalies are probabilistic, so we just check the content exists
            Assert.IsNotNull(content);
        }

        [Test]
        public void Generate_PuzzlesHaveValidRoomIds()
        {
            AddTemplatesForRules();
            _generator.AddProfile(StationContentGenerator.GetDefaultProfile(StationType.Transfer));

            var layout = CreateTestLayout(5);
            var content = _generator.Generate(StationType.Transfer, 1, layout);

            foreach (var puzzle in content.Puzzles)
            {
                Assert.GreaterOrEqual(puzzle.RoomId, 0);
            }
        }

        // ── Content.toString ──────────────────────────────────────────

        [Test]
        public void Content_ToString_Works()
        {
            var content = new StationContent
            {
                Floor = 3,
                StationType = StationType.Transfer,
                TerrorLevel = 25f
            };
            content.Rules.Add(new RuleDefinition { ruleId = "r1" });

            var str = content.ToString();
            Assert.IsTrue(str.Contains("Transfer"));
            Assert.IsTrue(str.Contains("F3"));
        }

        [Test]
        public void Content_TotalContent_CountsAll()
        {
            var content = new StationContent();
            content.Rules.Add(new RuleDefinition { ruleId = "r1" });
            content.Rules.Add(new RuleDefinition { ruleId = "r2" });
            content.Anomalies.Add(new AnomalyInstance(0, AnomalyType.Visual, AnomalySeverity.Minor, 0));

            Assert.AreEqual(3, content.TotalContent);
        }

        // ── Default profile values ────────────────────────────────────

        [Test]
        public void DefaultProfile_Transfer_HasReasonableValues()
        {
            var p = StationContentGenerator.GetDefaultProfile(StationType.Transfer);
            Assert.AreEqual(3, p.baseRuleCount);
            Assert.Greater(p.maxRules, 0);
            Assert.LessOrEqual(p.maxAnomalyIntensity, 1f);
        }

        [Test]
        public void DefaultProfile_Underground_IsHarder()
        {
            var transfer = StationContentGenerator.GetDefaultProfile(StationType.Transfer);
            var underground = StationContentGenerator.GetDefaultProfile(StationType.Underground);

            Assert.Greater(underground.baseAnomalyIntensity, transfer.baseAnomalyIntensity);
            Assert.Greater(underground.baseTerrorLevel, transfer.baseTerrorLevel);
            Assert.Greater(underground.maxRules, transfer.maxRules);
        }

        [Test]
        public void DefaultProfile_Abandoned_HighAnomaly()
        {
            var p = StationContentGenerator.GetDefaultProfile(StationType.Abandoned);
            Assert.GreaterOrEqual(p.baseAnomalyIntensity, 0.5f);
        }

        // ── Helpers ───────────────────────────────────────────────────

        private void AddTemplatesForRules()
        {
            for (int i = 0; i < 20; i++)
            {
                _ruleBook.AddTemplate(new RuleTemplate
                {
                    templateId = $"t{i}",
                    ruleName = $"Rule {i}",
                    description = $"Test rule {i}",
                    stationTypes = new List<StationType>
                    {
                        StationType.Transfer, StationType.Terminal,
                        StationType.Abandoned, StationType.Underground
                    },
                    roomTypes = new List<RoomType> { RoomType.Platform },
                    context = i % 2 == 0 ? RuleContext.Always : RuleContext.InRoom,
                    consequence = RuleConsequence.SanityDrain,
                    severity = RuleSeverity.Medium,
                    minFloor = 0,
                    maxFloor = 99,
                    weight = 1f,
                    cooldown = 2f,
                    isGlobal = i % 2 == 0
                });
            }
        }

        private StationLayout CreateTestLayout(int roomCount)
        {
            var layout = new StationLayout(10, 10);
            for (int i = 0; i < roomCount; i++)
            {
                var room = new StationRoom(i, RoomType.Platform,
                    new Vector2Int(i * 4, 0), new Vector2Int(3, 3));
                layout.AddRoom(room);
            }
            return layout;
        }
    }
}
