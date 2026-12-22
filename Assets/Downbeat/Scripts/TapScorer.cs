using System.Collections.Generic;

namespace Downbeat
{
    /// <summary>
    /// Calibrate: taps nearest a count-in step are ignored, then a fixed number of taps is counted,
    /// of which the first few are warm-up and left out of the statistics.
    /// </summary>
    public sealed class TapScorer
    {
        readonly double unit;
        readonly int countIn;
        readonly int skip;
        readonly int taps;
        readonly List<double> errors = new List<double>();

        public TapScorer(double unit, int countIn, int skip, int taps)
        {
            this.unit = unit;
            this.countIn = countIn;
            this.skip = skip;
            this.taps = taps;
        }

        public int Counted { get; private set; }
        public bool IsDone => Counted >= taps;
        public IReadOnlyList<double> Errors => errors;
        public double MedianMs => TimingStats.Median(errors) * 1000;
        public double StdDevMs => TimingStats.StdDev(errors) * 1000;

        /// <summary>Returns the tap's signed error in seconds (negative = early), counted or not.</summary>
        public double Add(double songTime)
        {
            double error = TimingStats.SignedError(songTime, unit);
            if (IsDone || TimingStats.NearestStep(songTime, unit) < countIn) return error;
            if (Counted++ >= skip) errors.Add(error);
            return error;
        }
    }
}
