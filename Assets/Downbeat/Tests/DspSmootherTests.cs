using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Downbeat.Tests
{
    public class DspSmootherTests
    {
        const double Buffer = 1024.0 / 48000.0;
        const double Frame = 1.0 / 72.0;

        static double Stepped(double time) => Math.Floor(time / Buffer) * Buffer;

        [TestCase(0.0, 0.0)]
        [TestCase(1e6, 1e6)]
        [TestCase(1e6, 37.0)] // the two clocks need not share an origin
        public void SteppedClock_IsSmoothAndNeverDecreases(double realtimeStart, double dspStart)
        {
            var random = new Random(12345);
            var smoother = new DspSmoother();
            var errors = new List<double>();
            double previous = double.NegativeInfinity;

            for (int i = 0; i < 72 * 60; i++)
            {
                double elapsed = 0.01 + i * Frame + (random.NextDouble() - 0.5) * 0.004;
                double smoothed = smoother.Update(realtimeStart + elapsed, dspStart + Stepped(elapsed));

                Assert.GreaterOrEqual(smoothed, previous);
                previous = smoothed;
                if (i >= 60) errors.Add(smoothed - dspStart - elapsed);
            }

            // Constant lag of half a buffer, because the raw clock is 0 to 1 buffer behind.
            Assert.AreEqual(-Buffer / 2, errors.Average(), 0.001);
            // The raw stepped clock has an SD of 6.2 ms and a range of one buffer (21.3 ms).
            Assert.Less(TimingStats.StdDev(errors), 0.0015);
            Assert.Less(errors.Max() - errors.Min(), 0.3 * Buffer);
        }

        [Test]
        public void FirstSample_ReturnsRaw_ThenAveragesAndClamps()
        {
            var smoother = new DspSmoother();
            Assert.IsNaN(smoother.DspTimeAt(1.0));
            Assert.AreEqual(5.0, smoother.Update(1.0, 5.0));
            Assert.AreEqual(5.01, smoother.Update(1.0, 5.02), 1e-9);
            Assert.AreEqual(5.01, smoother.Update(1.0, 5.0), 1e-9); // mean falls, result does not
        }

        [Test]
        public void JumpForwards_ResyncsToRaw()
        {
            var smoother = Warm();
            Assert.AreEqual(11.0, smoother.Update(1.0, 11.0), 1e-9);
            Assert.AreEqual(11.0 + Frame, smoother.Update(1.0 + Frame, 11.0 + Frame), 1e-9);
        }

        [Test]
        public void AudioFallsBehind_HoldsUntilItCatchesUp()
        {
            var smoother = Warm();
            double before = smoother.Update(1.0, 1.0);

            // Realtime ran on for 10 s while audio was paused, then audio resumed 0.1 s behind.
            for (int i = 0; i <= 7; i++)
                Assert.AreEqual(before, smoother.Update(11.0 + i * Frame, 0.9 + i * Frame));

            Assert.AreEqual(1.1, smoother.Update(11.2, 1.1), 1e-9);
        }

        [Test]
        public void DspTimeAt_UsesTheFitAndChangesNothing()
        {
            var a = Warm();
            var b = Warm();
            Assert.AreEqual(0.95, a.DspTimeAt(0.95), 1e-9);
            a.DspTimeAt(500.0);
            Assert.AreEqual(b.Update(1.0, 1.0), a.Update(1.0, 1.0), 1e-12);
        }

        // Both clocks equal and unstepped, up to one frame before 1.0 s.
        static DspSmoother Warm()
        {
            var smoother = new DspSmoother();
            for (int i = 70; i >= 1; i--)
                smoother.Update(1.0 - i * Frame, 1.0 - i * Frame);
            return smoother;
        }
    }
}
