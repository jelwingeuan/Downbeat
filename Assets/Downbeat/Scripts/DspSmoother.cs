using System;

namespace Downbeat
{
    /// <summary>
    /// dspTime advances in buffer-sized jumps. This averages its offset from realtime over recent
    /// frames to give a smooth clock. It lags the true audio position by about half a buffer.
    /// The two clocks are assumed to run at the same speed, which holds over a window this short.
    /// </summary>
    public sealed class DspSmoother
    {
        const double ResyncSeconds = 0.050;

        readonly double[] offsets;
        int count;
        int next;
        double offset = double.NaN; // dsp time minus realtime
        double last = double.NegativeInfinity;

        public DspSmoother(int samples = 60)
        {
            if (samples < 1) throw new ArgumentException("Need at least 1 sample.", nameof(samples));
            offsets = new double[samples];
        }

        /// <summary>Adds a sample and returns the smoothed dsp time now. Never decreases.</summary>
        public double Update(double realtime, double dspTime)
        {
            double sample = dspTime - realtime;
            if (Math.Abs(sample - offset) > ResyncSeconds) count = 0; // audio paused or jumped

            offsets[next] = sample;
            next = (next + 1) % offsets.Length;
            count = Math.Min(count + 1, offsets.Length);

            double sum = 0;
            for (int age = 1; age <= count; age++)
                sum += offsets[(next - age + offsets.Length) % offsets.Length];
            offset = sum / count;

            // Also applies to a resync: it can jump forwards, but if the audio clock fell behind,
            // the result holds still until the audio clock catches up.
            last = Math.Max(last, DspTimeAt(realtime));
            return last;
        }

        /// <summary>
        /// Converts a recent realtime (such as an input event's). Changes nothing, and is not
        /// clamped, so a time in the past gives a value in the past. NaN before any sample.
        /// </summary>
        public double DspTimeAt(double realtime) => realtime + offset;
    }
}
