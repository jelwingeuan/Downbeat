using NUnit.Framework;

namespace Downbeat.Tests
{
    public class TestMenuTests
    {
        [Test]
        public void Next_WrapsFromLastItemToFirst()
        {
            var menu = new TestMenu();
            for (int i = 0; i < 2; i++) menu.Next();
            Assert.AreEqual(TestMenu.Item.Tutorial, menu.Selected);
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
            Assert.AreEqual(TestMenu.Item.Calibrate, menu.Activate());
            Assert.AreEqual("speaker", menu.OutputLabel);
        }

        [Test]
        public void Results_AreKeptPerOutput_AndReplacedByTheLatest()
        {
            var menu = new TestMenu();
            Assert.AreSame(TestResult.NotRun, menu.ResultOf(TestMenu.Item.Calibrate));

            menu.SetResult(TestMenu.Item.Calibrate, TestResult.Good("+3 ms PASS"));
            menu.Activate(); // to wired
            Assert.AreSame(TestResult.NotRun, menu.ResultOf(TestMenu.Item.Calibrate));
            menu.SetResult(TestMenu.Item.Calibrate, TestResult.StoppedEarly);

            menu.Activate(); // back to speaker
            Assert.AreEqual("+3 ms PASS", menu.ResultOf(TestMenu.Item.Calibrate).Text);
            Assert.AreSame(TestResult.NotRun, menu.ResultOf(TestMenu.Item.Tutorial));
            menu.SetResult(TestMenu.Item.Calibrate, TestResult.StoppedEarly);
            Assert.AreSame(TestResult.StoppedEarly, menu.ResultOf(TestMenu.Item.Calibrate));
        }
    }
}
