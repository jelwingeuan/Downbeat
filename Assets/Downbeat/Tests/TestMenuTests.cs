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

        [Test]
        public void Results_AreKeptPerOutput_AndReplacedByTheLatest()
        {
            var menu = new TestMenu();
            Assert.AreSame(TestResult.NotRun, menu.ResultOf(TestMenu.Item.PressToSound));

            menu.SetResult(TestMenu.Item.PressToSound, TestResult.Good("Needs recording"));
            menu.Activate(); // to wired
            Assert.AreSame(TestResult.NotRun, menu.ResultOf(TestMenu.Item.PressToSound));
            menu.SetResult(TestMenu.Item.PressToSound, TestResult.StoppedEarly);

            menu.Activate(); // back to speaker
            Assert.AreEqual("Needs recording", menu.ResultOf(TestMenu.Item.PressToSound).Text);
            Assert.AreSame(TestResult.NotRun, menu.ResultOf(TestMenu.Item.BeatStability));
            menu.SetResult(TestMenu.Item.PressToSound, TestResult.StoppedEarly);
            Assert.AreSame(TestResult.StoppedEarly, menu.ResultOf(TestMenu.Item.PressToSound));
        }
    }
}
