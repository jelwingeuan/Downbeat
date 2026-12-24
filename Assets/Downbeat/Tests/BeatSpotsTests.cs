using System;
using System.Linq;
using NUnit.Framework;

namespace Downbeat.Tests
{
    public class BeatSpotsTests
    {
        [Test]
        public void EveryBarUsesAllFourSpots_AndNoBeatRepeatsTheTwoBefore()
        {
            for (int seed = 0; seed < 500; seed++)
            {
                int[] spots = BeatSpots.Shuffle(64, new Random(seed));
                Assert.AreEqual(64, spots.Length);
                for (int bar = 0; bar < 16; bar++)
                    CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3 }, spots.Skip(bar * 4).Take(4),
                        $"seed {seed}, bar {bar + 1}");
                for (int beat = 1; beat < 64; beat++)
                {
                    Assert.AreNotEqual(spots[beat - 1], spots[beat], $"seed {seed}, beat {beat}");
                    if (beat > 1) Assert.AreNotEqual(spots[beat - 2], spots[beat], $"seed {seed}, beat {beat}");
                }
            }
        }

        [Test]
        public void Beat1_ComesOutOfEverySpot_AndPlaysDiffer()
        {
            int[] spots = BeatSpots.Shuffle(64, new Random(1));
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3 },
                Enumerable.Range(0, 16).Select(bar => spots[bar * 4]).Distinct());
            CollectionAssert.AreNotEqual(spots, BeatSpots.Shuffle(64, new Random(2)));
        }
    }
}
