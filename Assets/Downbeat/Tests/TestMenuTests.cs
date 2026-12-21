using NUnit.Framework;

namespace Downbeat.Tests
{
    public class TestMenuTests
    {
        [Test]
        public void Next_WrapsFromLastItemToFirst()
        {
            var menu = new TestMenu();
            for (int i = 0; i < 5; i++) menu.Next();
            Assert.AreEqual(TestMenu.Item.PatternCheck, menu.Selected);
            menu.Next();
            Assert.AreEqual(TestMenu.Item.Output, menu.Selected);
        }

        [Test]
        public void Activate_OnOutput_TogglesSpeakerAndWired()
        {
            var menu = new TestMenu();
            Assert.AreEqual("speaker", menu.OutputLabel);
            Assert.IsNull(menu.Activate());
            Assert.AreEqual("wired", menu.OutputLabel);
            Assert.IsNull(menu.Activate());
            Assert.AreEqual("speaker", menu.OutputLabel);
        }

        [Test]
        public void Activate_OnATest_ReturnsItAndKeepsOutput()
        {
            var menu = new TestMenu();
            menu.Next();
            Assert.AreEqual(TestMenu.Item.PressToSound, menu.Activate());
            Assert.AreEqual("speaker", menu.OutputLabel);
        }
    }
}
