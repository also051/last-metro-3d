namespace LastMetro.Tests.EditMode
{
    using NUnit.Framework;
    using LastMetro.Interaction;
    using LastMetro.Player;

    public class InteractionUITests
    {
        private InteractionUIManager _uiManager;

        [SetUp]
        public void SetUp()
        {
            _uiManager = new InteractionUIManager();
        }

        [Test]
        public void CurrentPrompt_Default_Invisible()
        {
            Assert.IsFalse(_uiManager.IsVisible);
            Assert.IsFalse(_uiManager.CurrentPrompt.IsVisible);
        }

        [Test]
        public void ShowPrompt_SetsVisible()
        {
            _uiManager.ShowPrompt("开门");
            Assert.IsTrue(_uiManager.IsVisible);
            Assert.IsTrue(_uiManager.CurrentPrompt.IsVisible);
        }

        [Test]
        public void ShowPrompt_SetsText()
        {
            _uiManager.ShowPrompt("拾取钥匙", "F");
            Assert.AreEqual("拾取钥匙", _uiManager.CurrentPrompt.PromptText);
            Assert.AreEqual("F", _uiManager.CurrentPrompt.ActionKey);
        }

        [Test]
        public void HidePrompt_ClearsVisible()
        {
            _uiManager.ShowPrompt("开门");
            _uiManager.HidePrompt();
            Assert.IsFalse(_uiManager.IsVisible);
            Assert.IsFalse(_uiManager.CurrentPrompt.IsVisible);
        }

        [Test]
        public void UpdateFromTarget_WithTarget_ShowsPrompt()
        {
            var interactable = new TestPromptInteractable("开灯", "E");
            _uiManager.UpdateFromTarget(interactable);
            Assert.IsTrue(_uiManager.IsVisible);
            Assert.AreEqual("开灯", _uiManager.CurrentPrompt.PromptText);
        }

        [Test]
        public void UpdateFromTarget_NoTarget_HidesPrompt()
        {
            _uiManager.ShowPrompt("开门");
            _uiManager.UpdateFromTarget(null);
            Assert.IsFalse(_uiManager.IsVisible);
        }

        [Test]
        public void PromptData_ToString_WhenVisible()
        {
            var data = new InteractionPromptData("开门", "E", true);
            Assert.AreEqual("[E] 开门", data.ToString());
        }

        [Test]
        public void PromptData_ToString_WhenHidden()
        {
            var data = InteractionPromptData.Hidden;
            Assert.AreEqual(string.Empty, data.ToString());
        }

        [Test]
        public void SetActionKey_ChangesKey()
        {
            _uiManager.SetActionKey("F");
            _uiManager.ShowPrompt("交互");
            Assert.AreEqual("F", _uiManager.CurrentPrompt.ActionKey);
        }

        [Test]
        public void SetActionKey_Null_DefaultsToE()
        {
            _uiManager.SetActionKey(null);
            _uiManager.ShowPrompt("交互");
            Assert.AreEqual("E", _uiManager.CurrentPrompt.ActionKey);
        }

        private class TestPromptInteractable : IInteractable
        {
            public string InteractionPrompt { get; }
            public bool CanInteract() => true;
            public void OnInteract() { }

            public TestPromptInteractable(string prompt, string key)
            {
                InteractionPrompt = prompt;
            }
        }
    }
}
