using System;
using System.Linq;
using NUnit.Framework;

namespace Downbeat.Tests
{
    public class HitJudgeTests
    {
        const double Beat = 0.5; // 120 bpm
        const int Beats = 64;

        static readonly Grade[] Grades = (Grade[])Enum.GetValues(typeof(Grade));

        static HitJudge NewJudge() => new HitJudge(MeterPattern.FourFour(120), Beats, firstAccentBar: 5);

        /// <summary>Presses the right button on beats from..to-1, all with the same error.</summary>
        static void Play(HitJudge judge, int from, int to, double error = 0)
        {
            for (int beat = from; beat < to; beat++) judge.Press(judge.WantsAccent(beat), beat * Beat + error);
        }

        static void AssertGraded(HitResult? result, int beat, Grade grade, bool wrongButton = false)
        {
            Assert.IsNotNull(result);
            Assert.AreEqual(HitKind.Graded, result.Value.Kind);
            Assert.AreEqual(beat, result.Value.Beat);
            Assert.AreEqual(grade, result.Value.Grade);
            Assert.AreEqual(wrongButton, result.Value.WrongButton);
        }

        static void AssertExtra(HitResult? result, int beat)
        {
            Assert.IsNotNull(result);
            Assert.AreEqual(HitKind.Extra, result.Value.Kind);
            Assert.AreEqual(beat, result.Value.Beat);
            Assert.IsFalse(result.Value.OnBeat);
        }

        static void AssertMiss(HitResult? result, int beat)
        {
            Assert.IsNotNull(result);
            Assert.AreEqual(HitKind.Miss, result.Value.Kind);
            Assert.AreEqual(beat, result.Value.Beat);
            Assert.IsFalse(result.Value.OnBeat);
        }

        static void AssertEveryClosedBeatIsCountedOnce(HitJudge judge) =>
            Assert.AreEqual(judge.Closed, Grades.Sum(judge.Count) + judge.Misses);

        // A press exactly on a limit is inside it. Beat 10 is at 5 s, where 5.03 - 5 is a little over 0.03.
        [TestCase(0, Grade.Perfect)]
        [TestCase(30, Grade.Perfect)]
        [TestCase(30.01, Grade.Great)]
        [TestCase(50, Grade.Great)]
        [TestCase(50.01, Grade.Good)]
        [TestCase(70, Grade.Good)]
        [TestCase(70.01, Grade.Mid)]
        [TestCase(90, Grade.Mid)]
        [TestCase(90.01, Grade.Bad)]
        [TestCase(120, Grade.Bad)]
        [TestCase(120.01, Grade.Terrible)]
        [TestCase(249, Grade.Terrible)]
        public void Grade_ByDistanceFromTheBeat_EarlyAndLate(double ms, Grade expected)
        {
            foreach (int beat in new[] { 0, 10, 63 })
            foreach (int sign in new[] { -1, 1 })
            {
                HitJudge judge = NewJudge();
                HitResult? result = judge.Press(false, beat * Beat + sign * ms / 1000);
                AssertGraded(result, beat, expected);
                Assert.AreEqual(sign * ms / 1000, result.Value.Error, 1e-9);
                Assert.AreEqual(expected <= Grade.Mid, result.Value.OnBeat);
            }
        }

        [Test]
        public void WantsAccent_OnlyOnBeat1FromBar5()
        {
            HitJudge judge = NewJudge();
            int[] accents = Enumerable.Range(0, Beats).Where(judge.WantsAccent).ToArray();
            CollectionAssert.AreEqual(new[] { 16, 20, 24, 28, 32, 36, 40, 44, 48, 52, 56, 60 }, accents);
            Assert.AreEqual(12, judge.AccentBeats);
            Assert.AreEqual(52, judge.HitBeats);
        }

        [Test]
        public void Bar5_ChangesTheRightButtonOnBeat1Only()
        {
            HitJudge judge = NewJudge();
            AssertGraded(judge.Press(false, 12 * Beat), 12, Grade.Perfect); // bar 4, beat 1
            AssertGraded(judge.Press(true, 13 * Beat), 13, Grade.Perfect, wrongButton: true);
            AssertGraded(judge.Press(true, 16 * Beat), 16, Grade.Perfect);
            AssertGraded(judge.Press(false, 17 * Beat), 17, Grade.Perfect);
            AssertGraded(judge.Press(false, 20 * Beat), 20, Grade.Perfect, wrongButton: true);
        }

        [Test]
        public void WrongButton_KeepsTheTimeGrade_ButIsNotOnTheBeat()
        {
            HitJudge judge = NewJudge();
            Play(judge, 0, 3);
            HitResult? result = judge.Press(true, 3 * Beat + 0.06);
            AssertGraded(result, 3, Grade.Good, wrongButton: true);
            Assert.IsFalse(result.Value.OnBeat);
            Assert.AreEqual(0, judge.Combo);
            Assert.AreEqual(1, judge.Count(Grade.Good));
            Assert.AreEqual(1, judge.WrongButtons);
            Assert.AreEqual(3, judge.OnBeat);
        }

        [Test]
        public void NoPress_IsAMissHalfABeatAfter()
        {
            HitJudge judge = NewJudge();
            Assert.IsNull(judge.Advance(0.249));
            AssertMiss(judge.Advance(0.251), 0);
            Assert.IsNull(judge.Advance(0.260)); // shown once
            Assert.AreEqual(1, judge.Misses);
            Assert.AreEqual(1, judge.Closed);
        }

        [Test]
        public void PressOnAHitBeat_IsAnExtraHit()
        {
            HitJudge judge = NewJudge();
            Play(judge, 0, 5);
            AssertExtra(judge.Press(false, 4 * Beat + 0.1), 4);
            Assert.AreEqual(1, judge.Extras);
            Assert.AreEqual(0, judge.Combo);
            Assert.AreEqual(5, judge.OnBeat); // the beat keeps its first result
        }

        [Test]
        public void LateTerrible_ClosesTheBeat()
        {
            HitJudge judge = NewJudge();
            Play(judge, 0, 2);
            AssertGraded(judge.Press(false, 2 * Beat + 0.2), 2, Grade.Terrible);
            Assert.AreEqual(0, judge.Combo);
            AssertExtra(judge.Press(false, 2 * Beat + 0.24), 2);
            Assert.IsNull(judge.Advance(2 * Beat + 0.26));
            Assert.AreEqual(1, judge.Count(Grade.Terrible));
            Assert.AreEqual(0, judge.Misses);
        }

        [Test]
        public void EarlyTerrible_ThenAGoodPress_GivesTheBeatToTheGoodPress()
        {
            HitJudge judge = NewJudge();
            Play(judge, 0, 2);
            AssertGraded(judge.Press(true, 2 * Beat - 0.2), 2, Grade.Terrible, wrongButton: true);
            Assert.AreEqual(0, judge.Combo);
            Assert.AreEqual(2, judge.Closed);
            AssertGraded(judge.Press(false, 2 * Beat + 0.12), 2, Grade.Bad);
            Assert.AreEqual(3, judge.Closed);
            Assert.AreEqual(1, judge.Extras);
            Assert.AreEqual(0, judge.Count(Grade.Terrible));
            Assert.AreEqual(1, judge.Count(Grade.Bad));
            Assert.AreEqual(0, judge.WrongButtons); // the early press was only an extra hit
            Assert.AreEqual(0, judge.Early);
        }

        [Test]
        public void EarlyTerrible_ThenNothing_IsTerribleAndNotAMiss()
        {
            HitJudge judge = NewJudge();
            AssertGraded(judge.Press(false, Beat - 0.2), 1, Grade.Terrible); // also closes beat 0 as a miss
            Assert.IsNull(judge.Advance(1.5 * Beat + 0.001));
            Assert.AreEqual(2, judge.Closed);
            Assert.AreEqual(1, judge.Count(Grade.Terrible));
            Assert.AreEqual(1, judge.Misses);
            Assert.AreEqual(0, judge.Extras);
            Assert.AreEqual(1, judge.Early);
        }

        [Test]
        public void SecondTerribleOnTheSameBeat_IsAnExtraHit()
        {
            HitJudge judge = NewJudge();
            judge.Press(false, Beat - 0.24);
            AssertExtra(judge.Press(false, Beat - 0.18), 1);
            AssertExtra(judge.Press(false, Beat + 0.2), 1);
            judge.Advance(1.5 * Beat + 0.001);
            Assert.AreEqual(1, judge.Count(Grade.Terrible));
            Assert.AreEqual(2, judge.Extras);
            AssertEveryClosedBeatIsCountedOnce(judge);
        }

        [TestCase(Grade.Perfect, 0.00, 6)]
        [TestCase(Grade.Mid, 0.09, 6)]
        [TestCase(Grade.Bad, 0.10, 0)]
        [TestCase(Grade.Terrible, 0.20, 0)]
        [TestCase(Grade.Terrible, -0.20, 0)]
        public void Combo_GrowsFromPerfectToMid_AndResetsOtherwise(Grade grade, double error, int expected)
        {
            HitJudge judge = NewJudge();
            Play(judge, 0, 5);
            AssertGraded(judge.Press(false, 5 * Beat + error), 5, grade);
            Assert.AreEqual(expected, judge.Combo);
            Assert.AreEqual(Math.Max(5, expected), judge.BestCombo);
        }

        [Test]
        public void Combo_ResetsOnAMiss_AndKeepsTheBest()
        {
            HitJudge judge = NewJudge();
            Play(judge, 0, 5);
            judge.Advance(5.5 * Beat + 0.001);
            Assert.AreEqual(0, judge.Combo);
            Play(judge, 6, 8);
            Assert.AreEqual(2, judge.Combo);
            Assert.AreEqual(5, judge.BestCombo);
        }

        [Test]
        public void CountInPresses_AreIgnored_ButAPressJustBeforeBeat0Counts()
        {
            HitJudge judge = NewJudge();
            for (int click = -8; click < 0; click++)
            {
                Assert.IsNull(judge.Press(false, click * Beat));
                Assert.IsNull(judge.Advance(click * Beat));
            }
            Assert.IsNull(judge.Press(false, -0.251));
            Assert.AreEqual(0, judge.Extras);

            AssertGraded(judge.Press(false, -0.04), 0, Grade.Great);
            Assert.AreEqual(1, judge.Combo);
        }

        [Test]
        public void PressesAfterTheLastBeat_AreIgnored()
        {
            HitJudge judge = NewJudge();
            Play(judge, 0, Beats - 1);
            AssertGraded(judge.Press(false, 63 * Beat + 0.24), 63, Grade.Terrible);
            Assert.IsNull(judge.Press(false, 64 * Beat));
            Assert.IsNull(judge.Press(true, 70 * Beat));
            Assert.IsNull(judge.Advance(80 * Beat));
            Assert.AreEqual(Beats, judge.Closed);
            Assert.AreEqual(0, judge.Extras);
        }

        [Test]
        public void PressAfterTheEnd_StillLeavesTheLastBeatToBeShownAsAMiss()
        {
            HitJudge judge = NewJudge();
            Play(judge, 0, Beats - 1);
            Assert.IsNull(judge.Press(false, 64 * Beat));
            AssertMiss(judge.Advance(64 * Beat), 63);
        }

        [Test]
        public void FrozenFrame_ThenAPress_ClosesTheSkippedBeatsFirst()
        {
            HitJudge judge = NewJudge();
            Play(judge, 0, 4);
            judge.Advance(3 * Beat);
            // 4, 5 and 6 pass during the freeze. The press on 7 arrives before the next Advance.
            AssertGraded(judge.Press(false, 7 * Beat + 0.02), 7, Grade.Perfect);
            Assert.AreEqual(3, judge.Misses);
            Assert.AreEqual(8, judge.Closed);
            Assert.AreEqual(1, judge.Combo); // the misses ended the first combo before this press
            Assert.AreEqual(4, judge.BestCombo);
            Assert.IsNull(judge.Advance(7 * Beat + 0.03));
        }

        [Test]
        public void FrozenFrame_WithoutAPress_ReturnsTheNewestMiss()
        {
            HitJudge judge = NewJudge();
            AssertMiss(judge.Advance(5 * Beat), 4);
            Assert.AreEqual(5, judge.Misses);
        }

        [Test]
        public void PerfectPlayer_GetsEverything()
        {
            HitJudge judge = NewJudge();
            Play(judge, 0, Beats);
            Assert.AreEqual(64, judge.OnBeat);
            Assert.AreEqual(52, judge.HitsRight);
            Assert.AreEqual(12, judge.AccentsRight);
            Assert.AreEqual(64, judge.BestCombo);
            Assert.AreEqual(64, judge.Count(Grade.Perfect));
            Assert.AreEqual(0, judge.Early + judge.Late);
        }

        [Test]
        public void OnlyHits_GetsNoAccentsRight()
        {
            HitJudge judge = NewJudge();
            for (int beat = 0; beat < Beats; beat++) judge.Press(false, beat * Beat);
            Assert.AreEqual(52, judge.HitsRight);
            Assert.AreEqual(0, judge.AccentsRight);
            Assert.AreEqual(12, judge.WrongButtons);
            Assert.AreEqual(16, judge.BestCombo); // beats 0 to 15, then 16 wants an accent
        }

        [TestCase(-0.04, 40, 10, "Mostly early")]
        [TestCase(0.04, 40, 10, "Mostly late")]
        [TestCase(0.04, 9, 0, "Mostly late")]
        [TestCase(0.04, 8, 0, "Even")] // an eighth of the beats is not enough
        [TestCase(0.04, 28, 20, "Even")]
        [TestCase(0.02, 40, 0, "Even")] // Perfect leans to neither side
        public void Lean_NeedsAMarginOfMoreThanAnEighthOfTheBeats(double error, int count, int opposite, string expected)
        {
            HitJudge judge = NewJudge();
            Play(judge, 0, count, error);
            Play(judge, count, count + opposite, -error);
            Assert.AreEqual(expected, judge.Lean);
        }

        [Test]
        public void EarlyAndLate_CountGradedBeatsThatAreNotPerfect()
        {
            HitJudge judge = NewJudge();
            judge.Press(false, 0 * Beat - 0.03); // Perfect
            judge.Press(false, 1 * Beat - 0.04);
            judge.Press(false, 2 * Beat + 0.04);
            judge.Press(true, 3 * Beat + 0.20); // wrong button and Terrible still count
            judge.Press(false, 3 * Beat + 0.21); // an extra hit doesn't
            judge.Advance(5 * Beat);
            Assert.AreEqual(1, judge.Early);
            Assert.AreEqual(2, judge.Late);
        }

        [Test]
        public void RandomMasher_EveryClosedBeatIsCountedOnce()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var random = new Random(seed);
                HitJudge judge = NewJudge();
                int pressed = 0, graded = 0;
                double time = -2, frame = -2;
                while (time < 66 * Beat)
                {
                    time += random.NextDouble() * 0.6;
                    if (random.Next(3) > 0)
                    {
                        // Frames in between, sometimes frozen.
                        for (; frame < time && random.Next(20) > 0; frame += 1 / 72.0) judge.Advance(frame);
                    }
                    HitResult? result = judge.Press(random.Next(2) == 0, time);
                    if (result != null) pressed++;
                    AssertEveryClosedBeatIsCountedOnce(judge);
                }
                judge.Advance(66 * Beat);

                graded = Grades.Sum(judge.Count);
                Assert.AreEqual(Beats, judge.Closed);
                Assert.AreEqual(Beats, graded + judge.Misses);
                Assert.AreEqual(pressed, graded + judge.Extras, $"seed {seed}"); // no press is lost or counted twice
                Assert.LessOrEqual(judge.OnBeat, graded - judge.Count(Grade.Bad) - judge.Count(Grade.Terrible));
                Assert.AreEqual(judge.OnBeat, judge.HitsRight + judge.AccentsRight);
            }
        }
    }
}
