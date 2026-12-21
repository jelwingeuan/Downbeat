using System;

namespace Downbeat
{
    /// <summary>Timing test menu: Hit moves to the next item, Accent activates it.</summary>
    public sealed class TestMenu
    {
        public enum Item { Output, PressToSound, SoundToPicture, BeatStability, TapTest, PatternCheck }

        static readonly Item[] Items = (Item[])Enum.GetValues(typeof(Item));

        public Item Selected { get; private set; }
        public bool Wired { get; private set; }
        public string OutputLabel => Wired ? "wired" : "speaker";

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
