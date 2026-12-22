using System;
using System.Collections.Generic;

namespace Downbeat
{
    /// <summary>
    /// Timing test menu: Hit moves to the next item, Accent activates it.
    /// Keeps each test's latest result per output until the app closes.
    /// </summary>
    public sealed class TestMenu
    {
        public enum Item { Output, PressToSound, SoundToPicture, BeatStability, TapTest, PatternCheck }

        public static readonly Item[] Items = (Item[])Enum.GetValues(typeof(Item));

        readonly Dictionary<(bool wired, Item test), TestResult> results =
            new Dictionary<(bool wired, Item test), TestResult>();

        public Item Selected { get; private set; }
        public bool Wired { get; private set; }
        public string OutputLabel => Wired ? "wired" : "speaker";

        /// <summary>The test's latest result on the selected output.</summary>
        public TestResult ResultOf(Item test) =>
            results.TryGetValue((Wired, test), out TestResult result) ? result : TestResult.NotRun;

        public void SetResult(Item test, TestResult result) => results[(Wired, test)] = result;

        public void Next() => Selected = Items[((int)Selected + 1) % Items.Length];

        /// <summary>On Output, toggles speaker/wired and returns null. Otherwise returns the test to start.</summary>
        public Item? Activate()
        {
            if (Selected != Item.Output) return Selected;
            Wired = !Wired;
            return null;
        }
    }
}
