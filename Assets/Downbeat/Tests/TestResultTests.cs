using System.Globalization;
using System.Threading;
using NUnit.Framework;

namespace Downbeat.Tests
{
    public class TestResultTests
    {
        [TestCase(1, 0, 1000, "Redo: 1 skipped")]
        [TestCase(6, 500, 1000, "Redo: 6 skipped")]
        [TestCase(0, 11, 1000, "Redo: late frames")]
        [TestCase(0, 10, 1000, null)] // exactly 1% is allowed
        [TestCase(0, 1, 99, "Redo: late frames")]
        [TestCase(0, 0, 0, null)]
        public void BadRun_IsRedoForAnySkippedClickOrOver1PercentLateFrames(
            int skipped, int late, int frames, string expected)
        {
            TestResult result = TestResult.BadRun(skipped, late, frames);
            Assert.AreEqual(expected, result?.Text);
            if (result != null) Assert.IsTrue(result.IsRedo && !result.IsGood);
        }

        [Test]
        public void LateFrame_TookOverOneAndAHalfDisplayFrames()
        {
            Assert.IsFalse(TestResult.IsLateFrame(1.0 / 72, 72));
            Assert.IsFalse(TestResult.IsLateFrame(1.5 / 72, 72));
            Assert.IsTrue(TestResult.IsLateFrame(1.51 / 72, 72));
        }

        [Test]
        public void DelayRound_AllowsASpreadOfExactly35Ms()
        {
            Assert.AreSame(TestResult.CheckNotRun, TestResult.DelayRound(true, 35));
            Assert.AreSame(TestResult.Uneven, TestResult.DelayRound(true, 35.001));
            Assert.AreSame(TestResult.TooFewTaps, TestResult.DelayRound(false, double.NaN));
            Assert.IsFalse(TestResult.CheckNotRun.IsGood);
        }

        [TestCase(3.2, "+3 ms PASS")]
        [TestCase(0.3, "0 ms PASS")]
        [TestCase(-0.3, "0 ms PASS")]
        [TestCase(15.0, "+15 ms PASS")]
        [TestCase(-15.0, "-15 ms PASS")]
        [TestCase(15.4, "Redo: +15.4 ms")]
        [TestCase(-22.0, "Redo: -22.0 ms")]
        public void CheckRound_PassesWithin15MsEitherWay(double remainder, string expected)
        {
            CultureInfo previous = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
            try
            {
                TestResult result = TestResult.CheckRound(true, 0, remainder);
                Assert.AreEqual(expected, result.Text);
                Assert.AreEqual(expected.EndsWith("PASS"), result.IsGood);
                Assert.AreEqual(!result.IsGood, result.IsRedo);
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
        }

        [Test]
        public void CheckRound_WithTooFewTaps_IsNeverAPass()
        {
            Assert.AreSame(TestResult.TooFewTaps, TestResult.CheckRound(false, 0, 0));
        }

        [Test]
        public void CheckRound_WithUnevenTaps_IsNeverAPass()
        {
            Assert.IsTrue(TestResult.CheckRound(true, 35, 0).IsGood);
            Assert.AreSame(TestResult.Uneven, TestResult.CheckRound(true, 35.001, 0));
        }

        // Delay subtraction end to end: a player 80 ms late in both rounds.
        [Test]
        public void SamePlayerInBothRounds_LeavesNothingAfterTheFix()
        {
            TapScorer first = Tap(0.080), second = Tap(0.080);
            Assert.AreEqual(80, first.MedianMs, 1e-6);
            Assert.AreSame(TestResult.CheckNotRun, TestResult.DelayRound(first.IsDone, first.StdDevMs));
            Assert.AreEqual("0 ms PASS", TestResult.CheckRound(second.IsDone, second.StdDevMs,
                second.MedianMs - first.MedianMs).Text);
            Assert.AreEqual("Redo: +20.0 ms",
                TestResult.CheckRound(true, 0, Tap(0.100).MedianMs - first.MedianMs).Text);
        }

        static TapScorer Tap(double late)
        {
            var taps = new TapScorer(0.6, countIn: 4, skip: 4, taps: 16);
            for (int beat = 4; beat < 20; beat++) taps.Add(beat * 0.6 + late);
            return taps;
        }
    }
}
