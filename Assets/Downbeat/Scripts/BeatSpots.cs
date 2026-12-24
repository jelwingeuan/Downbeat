using System;

namespace Downbeat
{
    /// <summary>Which of the four spots around the player each beat comes out of.</summary>
    public static class BeatSpots
    {
        public const int Count = 4;

        /// <summary>
        /// Every bar of 4 uses each spot once. A beat never repeats the spot of the two beats before it,
        /// also across the bar line, because their rings are still showing.
        /// </summary>
        public static int[] Shuffle(int beats, Random random)
        {
            var spots = new int[beats];
            for (int beat = 0; beat < beats; beat++)
            {
                int taken = Math.Min(beat, Math.Max(2, beat % Count)); // this many beats back
                do spots[beat] = random.Next(Count);
                while (Array.IndexOf(spots, spots[beat], beat - taken, taken) >= 0);
            }
            return spots;
        }
    }
}
