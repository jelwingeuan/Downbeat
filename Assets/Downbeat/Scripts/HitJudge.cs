using System;

namespace Downbeat
{
    public enum Grade { Perfect, Great, Good, Mid, Bad, Terrible }

    public enum HitKind { Graded, Miss, Extra }

    /// <summary>What the player is told about one press or one missed beat.</summary>
    public readonly struct HitResult
    {
        public readonly int Beat;
        public readonly HitKind Kind;

        // For Graded only.
        public readonly Grade Grade;
        public readonly bool WrongButton;
        public readonly double Error; // seconds, negative when early

        public HitResult(int beat, HitKind kind, Grade grade = default, bool wrongButton = false, double error = 0)
        {
            Beat = beat;
            Kind = kind;
            Grade = grade;
            WrongButton = wrongButton;
            Error = error;
        }

        /// <summary>Perfect to Mid with the right button: what the combo and the score count.</summary>
        public bool OnBeat => Kind == HitKind.Graded && Grade <= Grade.Mid && !WrongButton;
    }

    /// <summary>
    /// Grades presses against a song whose beat 0 is at time 0, one press per beat. Beats close in order,
    /// each with one result: a grade, or a miss half a beat after it.
    /// </summary>
    public sealed class HitJudge
    {
        static readonly double[] Limits = { 0.030, 0.050, 0.070, 0.090, 0.120 }; // seconds, Perfect to Bad
        const double Rounding = 1e-9; // keeps a press exactly on a limit inside it

        readonly MeterPattern pattern;
        readonly int firstAccentBeat;
        readonly int[] counts = new int[Limits.Length + 1];
        HitResult? tooEarly; // an early Terrible on the next beat to close, which a better press can still replace

        /// <param name="firstAccentBar">Counted from 1. Before it, every beat wants a normal hit.</param>
        public HitJudge(MeterPattern pattern, int beats, int firstAccentBar)
        {
            this.pattern = pattern;
            Beats = beats;
            firstAccentBeat = (firstAccentBar - 1) * pattern.StepsPerBar;
            for (int beat = 0; beat < beats; beat++)
                if (WantsAccent(beat)) AccentBeats++;
        }

        public int Beats { get; }
        public int AccentBeats { get; }
        public int HitBeats => Beats - AccentBeats;

        /// <summary>Beats that have their result. The next one to close has this index.</summary>
        public int Closed { get; private set; }

        public int Combo { get; private set; }
        public int BestCombo { get; private set; }
        public int HitsRight { get; private set; }
        public int AccentsRight { get; private set; }
        public int OnBeat => HitsRight + AccentsRight;
        public int Misses { get; private set; }
        public int Extras { get; private set; }

        // Over graded beats, so extra hits are left out.
        public int WrongButtons { get; private set; }
        public int Early { get; private set; } // Perfect is neither early nor late
        public int Late { get; private set; }

        public int Count(Grade grade) => counts[(int)grade];

        /// <summary>One side has to lead by more than an eighth of the beats, or one stray hit would name it.</summary>
        public string Lean =>
            Math.Abs(Early - Late) <= Beats / 8 ? "Even" : Early > Late ? "Mostly early" : "Mostly late";

        /// <summary>The only place that decides which button a beat wants.</summary>
        public bool WantsAccent(int beat) => beat >= firstAccentBeat && pattern.IsAccent(beat);

        /// <summary>Null when the nearest beat is a count-in click or after the last beat: not graded.</summary>
        public HitResult? Press(bool accent, double time)
        {
            int beat = NearestBeat(time);
            if (beat < 0 || beat >= Beats) return null;
            CloseBefore(beat); // after a frozen frame, the press can arrive before Advance has closed these

            double error = time - pattern.StepTime(beat);
            Grade grade = GradeOf(error);
            if (beat < Closed || tooEarly != null && grade == Grade.Terrible)
            {
                Extras++;
                Combo = 0;
                return new HitResult(beat, HitKind.Extra);
            }

            var result = new HitResult(beat, HitKind.Graded, grade, accent != WantsAccent(beat), error);
            Combo = result.OnBeat ? Combo + 1 : 0;
            BestCombo = Math.Max(BestCombo, Combo);

            if (grade == Grade.Terrible && error < 0)
            {
                tooEarly = result;
                return result;
            }
            if (tooEarly != null) Extras++;
            Close(result);
            return result;
        }

        /// <summary>Closes the beats whose time has passed. Returns the newest one that was missed, if any.</summary>
        public HitResult? Advance(double time) => CloseBefore(NearestBeat(time));

        HitResult? CloseBefore(int beat)
        {
            HitResult? missed = null;
            while (Closed < Math.Min(beat, Beats))
            {
                if (tooEarly != null)
                {
                    Close(tooEarly.Value);
                    continue;
                }
                missed = new HitResult(Closed++, HitKind.Miss);
                Misses++;
                Combo = 0;
            }
            return missed;
        }

        void Close(HitResult result)
        {
            Closed++;
            tooEarly = null;
            counts[(int)result.Grade]++;
            if (result.WrongButton) WrongButtons++;
            if (result.OnBeat && WantsAccent(result.Beat)) AccentsRight++;
            else if (result.OnBeat) HitsRight++;
            if (result.Grade == Grade.Perfect) return;
            if (result.Error < 0) Early++;
            else Late++;
        }

        // Not TimingStats.NearestStep, which would count count-in presses as beat 0.
        int NearestBeat(double time) => (int)Math.Floor(time / pattern.UnitSeconds + 0.5);

        static Grade GradeOf(double error)
        {
            int grade = 0;
            while (grade < Limits.Length && Math.Abs(error) > Limits[grade] + Rounding) grade++;
            return (Grade)grade;
        }
    }
}
