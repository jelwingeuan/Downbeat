using NUnit.Framework;

namespace Downbeat.Tests
{
    public class TapScorerTests
    {
        const double Unit = 0.6; // 100 bpm

        [Test]
        public void IgnoresCountInTaps_SkipsWarmUp_AndStopsAtTheTapCount()
        {
            var scorer = new TapScorer(Unit, countIn: 4, skip: 4, taps: 16);
            scorer.Add(2 * Unit + 0.01); // during count-in
            Assert.AreEqual(0, scorer.Counted);

            for (int beat = 4; beat < 8; beat++) scorer.Add(beat * Unit + 0.1); // warm-up, left out
            for (int beat = 8; beat < 20; beat++) scorer.Add(beat * Unit + (beat % 2 == 0 ? -0.01 : 0.03));
            scorer.Add(20 * Unit); // after the last counted tap

            Assert.IsTrue(scorer.IsDone);
            Assert.AreEqual(16, scorer.Counted);
            Assert.AreEqual(12, scorer.Errors.Count);
            Assert.AreEqual(10.0, scorer.MedianMs, 1e-6);
            Assert.AreEqual(20.889, scorer.StdDevMs, 1e-3); // sample SD of six -10s and six +30s
        }

        [Test]
        public void Add_ReturnsSignedErrorEvenWhenNotCounted()
        {
            var scorer = new TapScorer(Unit, countIn: 4, skip: 4, taps: 16);
            Assert.AreEqual(-0.02, scorer.Add(Unit - 0.02), 1e-9);
            Assert.AreEqual(0.015, scorer.Add(5 * Unit + 0.015), 1e-9);
        }

        [Test]
        public void TapHalfwayBeforeTheFirstBeat_RoundsForwardIntoIt()
        {
            var scorer = new TapScorer(Unit, countIn: 4, skip: 0, taps: 16);
            scorer.Add(3.5 * Unit);
            Assert.AreEqual(1, scorer.Counted);
            Assert.AreEqual(-0.3, scorer.Errors[0], 1e-9);
        }
    }
}
