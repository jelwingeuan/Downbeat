using System;
using System.Collections.Generic;
using System.Linq;

namespace Downbeat
{
    public static class TimingStats
    {
        /// <summary>Nearest step, never below 0. Exactly halfway goes to the later step.</summary>
        public static int NearestStep(double time, double unit) =>
            Math.Max(0, (int)Math.Round(time / unit, MidpointRounding.AwayFromZero));

        /// <summary>Seconds from the nearest step: negative is early, positive is late.</summary>
        public static double SignedError(double time, double unit) =>
            time - NearestStep(time, unit) * unit;

        /// <summary>NaN when empty.</summary>
        public static double Median(IReadOnlyList<double> values)
        {
            if (values.Count == 0) return double.NaN;
            double[] sorted = values.OrderBy(v => v).ToArray();
            int mid = sorted.Length / 2;
            return sorted.Length % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2;
        }

        /// <summary>Sample standard deviation (n - 1). NaN for fewer than 2 values.</summary>
        public static double StdDev(IReadOnlyList<double> values)
        {
            if (values.Count < 2) return double.NaN;
            double mean = values.Average();
            return Math.Sqrt(values.Sum(v => (v - mean) * (v - mean)) / (values.Count - 1));
        }
    }
}
