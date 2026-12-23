using System;
using System.Globalization;

namespace Downbeat
{
    /// <summary>What the menu shows for a test's latest run, and the rules that decide it.</summary>
    public sealed class TestResult
    {
        public const double MaxSpreadMs = 35;
        public const double MaxRemainderMs = 15;

        public static readonly TestResult NotRun = new TestResult("Not run");
        public static readonly TestResult StoppedEarly = new TestResult("Stopped early");
        public static readonly TestResult CheckNotRun = new TestResult("Check not run");
        public static readonly TestResult TooFewTaps = Redo("too few taps");
        public static readonly TestResult Uneven = Redo("uneven");
        public static readonly TestResult LateFlash = Redo("late flash");

        public string Text { get; }
        public bool IsGood { get; private set; }
        public bool IsRedo { get; private set; }

        TestResult(string text) => Text = text;

        public static TestResult Good(string text) => new TestResult(text) { IsGood = true };
        static TestResult Redo(string reason) => new TestResult("Redo: " + reason) { IsRedo = true };

        public static bool IsLateFrame(double frameSeconds, double refreshHz) => frameSeconds > 1.5 / refreshHz;

        /// <summary>Redo if any click was skipped or more than 1% of frames were late. Otherwise null.</summary>
        public static TestResult BadRun(int skippedClicks, int lateFrames, int frames) =>
            skippedClicks > 0 ? Redo($"{skippedClicks} skipped")
            : lateFrames * 100L > frames ? Redo("late frames")
            : null;

        /// <summary>Calibrate round 1. CheckNotRun means the delay is good to save.</summary>
        public static TestResult DelayRound(bool enoughTaps, double spreadMs) =>
            !enoughTaps ? TooFewTaps : spreadMs > MaxSpreadMs ? Uneven : CheckNotRun;

        /// <summary>Calibrate round 2: remainderMs is the median minus the saved delay.</summary>
        public static TestResult CheckRound(bool enoughTaps, double spreadMs, double remainderMs) =>
            !enoughTaps ? TooFewTaps
            : spreadMs > MaxSpreadMs ? Uneven
            : Math.Abs(remainderMs) > MaxRemainderMs ? Redo(RemainderText(remainderMs))
            : Good(RemainderText(remainderMs) + " PASS");

        /// <summary>Whole ms, but one decimal past the limit, so 15.4 never reads as a failed "+15 ms".</summary>
        public static string RemainderText(double ms) =>
            ms.ToString(Math.Abs(ms) > MaxRemainderMs ? "+0.0;-0.0" : "+0;-0;0", CultureInfo.InvariantCulture) + " ms";
    }
}
