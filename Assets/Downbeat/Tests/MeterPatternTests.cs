using System;
using System.Linq;
using NUnit.Framework;

namespace Downbeat.Tests
{
    public class MeterPatternTests
    {
        static readonly TestCaseData[] Presets =
        {
            new TestCaseData(MeterPattern.FourFour(100), 4, 0.6, new[] { 0 }).SetName("Preset 4-4"),
            new TestCaseData(MeterPattern.ThreeFour(100), 3, 0.6, new[] { 0 }).SetName("Preset 3-4"),
            new TestCaseData(MeterPattern.FiveEight23(100), 5, 0.3, new[] { 0, 2 }).SetName("Preset 5-8 2+3"),
            new TestCaseData(MeterPattern.FiveEight32(100), 5, 0.3, new[] { 0, 3 }).SetName("Preset 5-8 3+2"),
            new TestCaseData(MeterPattern.SevenEight223(100), 7, 0.3, new[] { 0, 2, 4 }).SetName("Preset 7-8 2+2+3"),
            new TestCaseData(MeterPattern.SevenEight322(100), 7, 0.3, new[] { 0, 3, 5 }).SetName("Preset 7-8 3+2+2"),
        };

        [TestCaseSource(nameof(Presets))]
        public void Preset_HasExpectedBarAndAccentsOverTwoBars(
            MeterPattern pattern, int steps, double unit, int[] accents)
        {
            Assert.AreEqual(steps, pattern.StepsPerBar);
            Assert.AreEqual(unit, pattern.UnitSeconds, 1e-12);
            Assert.AreEqual(steps * unit, pattern.BarSeconds, 1e-12);

            int[] expected = accents.Concat(accents.Select(a => a + steps)).ToArray();
            int[] actual = Enumerable.Range(0, steps * 2).Where(pattern.IsAccent).ToArray();
            CollectionAssert.AreEqual(expected, actual);
        }

        [Test]
        public void Groups_AreTheOnesThePatternWasBuiltFrom()
        {
            CollectionAssert.AreEqual(new[] { 3, 2 }, MeterPattern.FiveEight32(100).Groups);
            CollectionAssert.AreEqual(new[] { 2, 2, 3 }, MeterPattern.SevenEight223(100).Groups);
        }

        [Test]
        public void StepTime_DoesNotDrift()
        {
            Assert.AreEqual(30000.0, MeterPattern.SevenEight223(100).StepTime(100000), 1e-9);
            Assert.AreEqual(60000.0, MeterPattern.FourFour(100).StepTime(100000), 1e-9);
        }

        [Test]
        public void Constructor_RejectsBadInput()
        {
            Assert.Throws<ArgumentException>(() => new MeterPattern("x", 0.5, null));
            Assert.Throws<ArgumentException>(() => new MeterPattern("x", 0.5, new int[0]));
            Assert.Throws<ArgumentException>(() => new MeterPattern("x", 0.5, new[] { 2, 0 }));
            Assert.Throws<ArgumentException>(() => new MeterPattern("x", 0, new[] { 4 }));
            Assert.Throws<ArgumentException>(() => new MeterPattern("x", -1, new[] { 4 }));
            Assert.Throws<ArgumentException>(() => new MeterPattern("x", double.NaN, new[] { 4 }));
            Assert.Throws<ArgumentException>(() => MeterPattern.FourFour(0));
        }
    }
}
