using NUnit.Framework;

namespace Downbeat.Tests
{
    public class TimingStatsTests
    {
        [Test]
        public void SignedError_IsNegativeWhenEarlyAndPositiveWhenLate()
        {
            Assert.AreEqual(-0.02, TimingStats.SignedError(1.18, 0.6), 1e-9);
            Assert.AreEqual(0.02, TimingStats.SignedError(1.22, 0.6), 1e-9);
            Assert.AreEqual(0.02, TimingStats.SignedError(60000.02, 0.6), 1e-9);
        }

        [TestCase(0.0, 0)]
        [TestCase(0.249, 0)]
        [TestCase(0.25, 1)] // exactly halfway goes to the later step
        [TestCase(0.749, 1)]
        [TestCase(0.75, 2)]
        [TestCase(-0.1, 0)]
        [TestCase(-5.0, 0)]
        public void NearestStep_Boundaries(double time, int expected)
        {
            Assert.AreEqual(expected, TimingStats.NearestStep(time, 0.5));
        }

        [Test]
        public void SignedError_BeforeTheFirstStep_IsMeasuredFromStepZero()
        {
            Assert.AreEqual(-0.9, TimingStats.SignedError(-0.9, 0.5), 1e-12);
        }

        [Test]
        public void Median_OddEvenEmpty_AndDoesNotMutate()
        {
            var values = new[] { 5.0, 1.0, 3.0 };
            Assert.AreEqual(3.0, TimingStats.Median(values));
            CollectionAssert.AreEqual(new[] { 5.0, 1.0, 3.0 }, values);
            Assert.AreEqual(2.5, TimingStats.Median(new[] { 4.0, 1.0, 3.0, 2.0 }));
            Assert.IsNaN(TimingStats.Median(new double[0]));
        }

        [Test]
        public void StdDev_IsSampleStandardDeviation()
        {
            // Squared deviations sum to 32, over n - 1 = 7.
            var values = new[] { 2.0, 4.0, 4.0, 4.0, 5.0, 5.0, 7.0, 9.0 };
            Assert.AreEqual(2.138089935, TimingStats.StdDev(values), 1e-9);
            Assert.IsNaN(TimingStats.StdDev(new[] { 1.0 }));
        }
    }
}
