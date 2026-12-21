using System;
using NUnit.Framework;

namespace Downbeat.Tests
{
    public class PatternSequenceTests
    {
        static PatternSequence FullCheck() => new PatternSequence("check",
            (MeterPattern.FiveEight23(100), 4), (MeterPattern.FiveEight32(100), 4),
            (MeterPattern.SevenEight223(100), 4), (MeterPattern.SevenEight322(100), 4));

        [Test]
        public void Combined_HasEveryStepAndTheSegmentsAccents()
        {
            var sequence = FullCheck();
            Assert.AreEqual(4 * 5 + 4 * 5 + 4 * 7 + 4 * 7, sequence.TotalSteps);
            Assert.AreEqual(0.3, sequence.Combined.UnitSeconds, 1e-12);

            for (int step = 0; step < sequence.TotalSteps; step++)
            {
                MeterPattern pattern = sequence.Locate(step, out _, out int stepInBar);
                Assert.AreEqual(pattern.IsAccent(stepInBar), sequence.Combined.IsAccent(step), $"step {step}");
            }
        }

        [TestCase(0, "5/8 (2+3)", 0, 0)]
        [TestCase(19, "5/8 (2+3)", 3, 4)]
        [TestCase(20, "5/8 (3+2)", 0, 0)]
        [TestCase(40, "7/8 (2+2+3)", 0, 0)]
        [TestCase(75, "7/8 (3+2+2)", 1, 0)]
        [TestCase(95, "7/8 (3+2+2)", 3, 6)]
        [TestCase(96, "5/8 (2+3)", 0, 0)]
        public void Locate_FindsPatternBarAndStep(int step, string name, int bar, int stepInBar)
        {
            MeterPattern pattern = FullCheck().Locate(step, out int foundBar, out int foundStep);
            Assert.AreEqual(name, pattern.Name);
            Assert.AreEqual(bar, foundBar);
            Assert.AreEqual(stepInBar, foundStep);
        }

        [Test]
        public void RejectsPatternsWithDifferentStepDurations()
        {
            Assert.Throws<ArgumentException>(() => new PatternSequence("mixed",
                (MeterPattern.FourFour(100), 1), (MeterPattern.FiveEight23(100), 1)));
        }
    }
}
