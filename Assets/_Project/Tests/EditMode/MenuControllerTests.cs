// ============================================================================
// MenuControllerTests.cs — Last Metro Edit Mode Tests
// ============================================================================
// Unit tests for MenuController menu actions and summary data.
// Run via Unity Test Runner (EditMode).
// ============================================================================

using NUnit.Framework;
using LastMetro.UI;
using LastMetro.Events;
using LastMetro.Foundation;

namespace LastMetro.Tests
{
    [TestFixture]
    public class MenuControllerTests
    {
        private MenuController _menu;

        [SetUp]
        public void SetUp()
        {
            EventBus.ResetForTesting();
            _menu = new MenuController();
        }

        // ----------------------------------------------------------------
        // TC-01: OnStartGame publishes event
        // ----------------------------------------------------------------

        [Test]
        public void OnStartGame_PublishesEvent()
        {
            MenuActionEvent received = default;
            EventBus.Subscribe<MenuActionEvent>(evt => received = evt);

            _menu.OnStartGame();

            Assert.AreEqual(MenuAction.StartGame, received.Action);
            Assert.AreEqual("main_menu", received.Source);
        }

        // ----------------------------------------------------------------
        // TC-02: OnContinueGame publishes event
        // ----------------------------------------------------------------

        [Test]
        public void OnContinueGame_PublishesEvent()
        {
            MenuActionEvent received = default;
            EventBus.Subscribe<MenuActionEvent>(evt => received = evt);

            _menu.OnContinueGame();

            Assert.AreEqual(MenuAction.ContinueGame, received.Action);
        }

        // ----------------------------------------------------------------
        // TC-03: OnJoinLobby publishes event
        // ----------------------------------------------------------------

        [Test]
        public void OnJoinLobby_PublishesEvent()
        {
            MenuActionEvent received = default;
            EventBus.Subscribe<MenuActionEvent>(evt => received = evt);

            _menu.OnJoinLobby();

            Assert.AreEqual(MenuAction.JoinLobby, received.Action);
        }

        // ----------------------------------------------------------------
        // TC-04: OnOpenSettings publishes event
        // ----------------------------------------------------------------

        [Test]
        public void OnOpenSettings_PublishesEvent()
        {
            MenuActionEvent received = default;
            EventBus.Subscribe<MenuActionEvent>(evt => received = evt);

            _menu.OnOpenSettings();

            Assert.AreEqual(MenuAction.Settings, received.Action);
        }

        // ----------------------------------------------------------------
        // TC-05: OnQuitGame publishes event
        // ----------------------------------------------------------------

        [Test]
        public void OnQuitGame_PublishesEvent()
        {
            MenuActionEvent received = default;
            EventBus.Subscribe<MenuActionEvent>(evt => received = evt);

            _menu.OnQuitGame();

            Assert.AreEqual(MenuAction.QuitGame, received.Action);
        }

        // ----------------------------------------------------------------
        // TC-06: OnResumeGame from pause
        // ----------------------------------------------------------------

        [Test]
        public void OnResumeGame_PublishesEvent()
        {
            MenuActionEvent received = default;
            EventBus.Subscribe<MenuActionEvent>(evt => received = evt);

            _menu.OnResumeGame();

            Assert.AreEqual(MenuAction.ResumeGame, received.Action);
            Assert.AreEqual("pause", received.Source);
        }

        // ----------------------------------------------------------------
        // TC-07: OnRestartGame from pause
        // ----------------------------------------------------------------

        [Test]
        public void OnRestartGame_PublishesEvent()
        {
            MenuActionEvent received = default;
            EventBus.Subscribe<MenuActionEvent>(evt => received = evt);

            _menu.OnRestartGame();

            Assert.AreEqual(MenuAction.RestartGame, received.Action);
            Assert.AreEqual("pause", received.Source);
        }

        // ----------------------------------------------------------------
        // TC-08: OnReturnToMenu from pause
        // ----------------------------------------------------------------

        [Test]
        public void OnReturnToMenu_PublishesEvent()
        {
            MenuActionEvent received = default;
            EventBus.Subscribe<MenuActionEvent>(evt => received = evt);

            _menu.OnReturnToMenu();

            Assert.AreEqual(MenuAction.ReturnToMenu, received.Action);
        }

        // ----------------------------------------------------------------
        // TC-09: OnRetryFloor from summary
        // ----------------------------------------------------------------

        [Test]
        public void OnRetryFloor_PublishesEvent()
        {
            MenuActionEvent received = default;
            EventBus.Subscribe<MenuActionEvent>(evt => received = evt);

            _menu.OnRetryFloor();

            Assert.AreEqual(MenuAction.RetryFloor, received.Action);
            Assert.AreEqual("summary", received.Source);
        }

        // ----------------------------------------------------------------
        // TC-10: OnNextFloor from summary
        // ----------------------------------------------------------------

        [Test]
        public void OnNextFloor_PublishesEvent()
        {
            MenuActionEvent received = default;
            EventBus.Subscribe<MenuActionEvent>(evt => received = evt);

            _menu.OnNextFloor();

            Assert.AreEqual(MenuAction.NextFloor, received.Action);
        }

        // ----------------------------------------------------------------
        // TC-11: SetSummaryData populates data
        // ----------------------------------------------------------------

        [Test]
        public void SetSummaryData_PopulatesData()
        {
            _menu.SetSummaryData(5, 300f, 1500, 8, 6, 3, 1, 4);

            var data = _menu.SummaryData;
            Assert.AreEqual(5, data.FloorReached);
            Assert.AreEqual(300f, data.TimeElapsed, 0.1f);
            Assert.AreEqual(1500, data.Score);
            Assert.AreEqual(8, data.AnomaliesDetected);
            Assert.AreEqual(6, data.AnomaliesResolved);
            Assert.AreEqual(3, data.PuzzlesSolved);
            Assert.AreEqual(1, data.PlayerDeaths);
            Assert.AreEqual(4, data.EntitiesAvoided);
        }

        // ----------------------------------------------------------------
        // TC-12: Grade calculation — S rank
        // ----------------------------------------------------------------

        [Test]
        public void Grade_SRank()
        {
            _menu.SetSummaryData(5, 300f, 2000, 10, 10, 5, 0, 5);
            Assert.AreEqual("S", _menu.SummaryData.Grade);
        }

        // ----------------------------------------------------------------
        // TC-13: Grade calculation — D rank
        // ----------------------------------------------------------------

        [Test]
        public void Grade_DRank()
        {
            _menu.SetSummaryData(1, 300f, 50, 1, 0, 0, 5, 0);
            Assert.AreEqual("D", _menu.SummaryData.Grade);
        }

        // ----------------------------------------------------------------
        // TC-14: ShowSummary publishes event
        // ----------------------------------------------------------------

        [Test]
        public void ShowSummary_PublishesEvent()
        {
            SummaryReadyEvent received = default;
            EventBus.Subscribe<SummaryReadyEvent>(evt => received = evt);

            _menu.SetSummaryData(3, 100f, 500, 5, 3, 2, 0, 1);
            _menu.ShowSummary();

            Assert.IsNotNull(received.Data);
            Assert.AreEqual(3, received.Data.FloorReached);
        }

        // ----------------------------------------------------------------
        // TC-15: ValidateSummaryData — valid
        // ----------------------------------------------------------------

        [Test]
        public void ValidateSummaryData_Valid_NoIssues()
        {
            _menu.SetSummaryData(3, 100f, 500, 5, 3, 2, 0, 1);
            var issues = _menu.ValidateSummaryData();
            Assert.AreEqual(0, issues.Count);
        }

        // ----------------------------------------------------------------
        // TC-16: ValidateSummaryData — resolved > detected
        // ----------------------------------------------------------------

        [Test]
        public void ValidateSummaryData_ResolvedMoreThanDetected_ReturnsIssue()
        {
            _menu.SetSummaryData(3, 100f, 500, 3, 5, 2, 0, 1);
            var issues = _menu.ValidateSummaryData();
            Assert.That(issues, Has.Some.Contains("解决异常数不能超过发现数"));
        }

        // ----------------------------------------------------------------
        // TC-17: MenuAction enum values
        // ----------------------------------------------------------------

        [Test]
        public void MenuAction_HasExpectedValues()
        {
            Assert.AreEqual(11, System.Enum.GetValues(typeof(MenuAction)).Length);
        }

        // ----------------------------------------------------------------
        // TC-18: SummaryData Reset
        // ----------------------------------------------------------------

        [Test]
        public void SummaryData_Reset_ClearsAll()
        {
            _menu.SetSummaryData(5, 300f, 1500, 8, 6, 3, 1, 4);
            _menu.SummaryData.Reset();

            Assert.AreEqual(0, _menu.SummaryData.FloorReached);
            Assert.AreEqual(0, _menu.SummaryData.Score);
            Assert.AreEqual("D", _menu.SummaryData.Grade);
        }

        // ----------------------------------------------------------------
        // TC-19: Grade — death penalty affects rank
        // ----------------------------------------------------------------

        [Test]
        public void Grade_DeathPenalty_LowersRank()
        {
            // Same score, no deaths vs many deaths
            _menu.SetSummaryData(5, 300f, 1500, 8, 6, 3, 0, 4);
            string gradeNoDeath = _menu.SummaryData.Grade;

            _menu.SetSummaryData(5, 300f, 1500, 8, 6, 3, 5, 4);
            string gradeDeath = _menu.SummaryData.Grade;

            // Death should lower the grade
            Assert.That(gradeDeath[0], Is.LessThanOrEqualTo(gradeNoDeath[0]));
        }

        // ----------------------------------------------------------------
        // TC-20: OnViewStats publishes event
        // ----------------------------------------------------------------

        [Test]
        public void OnViewStats_PublishesEvent()
        {
            MenuActionEvent received = default;
            EventBus.Subscribe<MenuActionEvent>(evt => received = evt);

            _menu.OnViewStats();

            Assert.AreEqual(MenuAction.ViewStats, received.Action);
        }
    }
}
