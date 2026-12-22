using System;
using System.Collections.Generic;
using System.Linq;

namespace Downbeat
{
    /// <summary>A repeating bar of equal steps, accented on the first step of each group.</summary>
    public sealed class MeterPattern
    {
        readonly bool[] accents;

        public string Name { get; }
        public double UnitSeconds { get; }
        public IReadOnlyList<int> Groups { get; }
        public int StepsPerBar => accents.Length;
        public double BarSeconds => StepsPerBar * UnitSeconds;

        public MeterPattern(string name, double unitSeconds, int[] groups)
        {
            if (!(unitSeconds > 0) || double.IsInfinity(unitSeconds))
                throw new ArgumentException("Step duration must be a positive number of seconds.", nameof(unitSeconds));
            if (groups == null || groups.Length == 0 || groups.Any(g => g < 1))
                throw new ArgumentException("Groups must be non-empty and all at least 1.", nameof(groups));

            Name = name;
            UnitSeconds = unitSeconds;
            Groups = groups;
            accents = new bool[groups.Sum()];
            int step = 0;
            foreach (int group in groups)
            {
                accents[step] = true;
                step += group;
            }
        }

        // bpm is always the quarter-note tempo, also for eighth-note patterns.
        public static MeterPattern Quarters(string name, double bpm, params int[] groups) =>
            new MeterPattern(name, 60.0 / bpm, groups);

        public static MeterPattern Eighths(string name, double bpm, params int[] groups) =>
            new MeterPattern(name, 30.0 / bpm, groups);

        public static MeterPattern FourFour(double bpm) => Quarters("4/4", bpm, 4);
        public static MeterPattern ThreeFour(double bpm) => Quarters("3/4", bpm, 3);
        public static MeterPattern FiveEight23(double bpm) => Eighths("5/8 (2+3)", bpm, 2, 3);
        public static MeterPattern FiveEight32(double bpm) => Eighths("5/8 (3+2)", bpm, 3, 2);
        public static MeterPattern SevenEight223(double bpm) => Eighths("7/8 (2+2+3)", bpm, 2, 2, 3);
        public static MeterPattern SevenEight322(double bpm) => Eighths("7/8 (3+2+2)", bpm, 3, 2, 2);

        /// <param name="step">Absolute step index from the start of the pattern, 0 or more.</param>
        public bool IsAccent(int step) => accents[step % accents.Length];

        public double StepTime(long step) => step * UnitSeconds;
    }
}
