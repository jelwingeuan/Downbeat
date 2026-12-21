using System;
using System.Collections.Generic;

namespace Downbeat
{
    /// <summary>
    /// Several patterns played back to back as one long MeterPattern, so the clock never restarts
    /// between them. All patterns must share the same step duration.
    /// </summary>
    public sealed class PatternSequence
    {
        readonly (MeterPattern pattern, int bars)[] segments;

        public MeterPattern Combined { get; }
        public int TotalSteps => Combined.StepsPerBar;

        public PatternSequence(string name, params (MeterPattern pattern, int bars)[] segments)
        {
            if (segments == null || segments.Length == 0)
                throw new ArgumentException("Need at least one segment.", nameof(segments));
            this.segments = segments;

            double unit = segments[0].pattern.UnitSeconds;
            var groups = new List<int>();
            foreach (var (pattern, bars) in segments)
            {
                if (pattern.UnitSeconds != unit)
                    throw new ArgumentException("All patterns must share one step duration.", nameof(segments));
                if (bars < 1) throw new ArgumentException("Bars must be at least 1.", nameof(segments));

                for (int bar = 0; bar < bars; bar++)
                for (int step = 0; step < pattern.StepsPerBar; step++)
                {
                    if (pattern.IsAccent(step)) groups.Add(1); // step 0 is always an accent
                    else groups[groups.Count - 1]++;
                }
            }

            Combined = new MeterPattern(name, unit, groups.ToArray());
        }

        /// <summary>The pattern playing at an absolute step, with 0-based bar and step within it.</summary>
        public MeterPattern Locate(int step, out int bar, out int stepInBar)
        {
            step %= TotalSteps;
            foreach (var (pattern, bars) in segments)
            {
                int length = pattern.StepsPerBar * bars;
                if (step < length)
                {
                    bar = step / pattern.StepsPerBar;
                    stepInBar = step % pattern.StepsPerBar;
                    return pattern;
                }
                step -= length;
            }
            throw new InvalidOperationException("Unreachable: step is within TotalSteps.");
        }
    }
}
