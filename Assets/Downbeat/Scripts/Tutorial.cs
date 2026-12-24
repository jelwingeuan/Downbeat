using System;
using System.IO;
using UnityEngine;

namespace Downbeat
{
    /// <summary>
    /// The 4/4 tutorial: ready screen, 2 bars of count-in, 16 bars of song, summary. Bars 1 to 4 want a hit on
    /// every beat, then beat 1 wants an accent.
    /// </summary>
    public sealed class Tutorial
    {
        public const double Bpm = 120; // of Tutorial44.wav
        public const int Bars = 16;
        public const int FirstAccentBar = 5;
        public const int CountInClicks = 8;

        const double RingSeconds = 1; // the song ends with a hit one beat after the last graded beat
        const double ResultSeconds = 0.8;
        // Or a player still in the rhythm would start again by accident.
        const double SummaryLockSeconds = 2;

        enum State { Ready, Playing, Summary }

        readonly MeterPattern pattern = MeterPattern.FourFour(Bpm);
        readonly RhythmClock clock;
        readonly TimingTestView view;
        readonly TestMenu menu;
        readonly AudioSource song;
        readonly TutorialStage stage;

        State state;
        double stateSince;
        double? delayMs; // null when not calibrated
        double shift; // clock time of the song's first beat, as this player hears and presses it
        PressLog log; // null unless playing
        FrameCounter frames;
        HitJudge judge;
        int presses;
        int shownBeat;
        HitResult? result; // on screen now
        double resultAt;
        bool textStale;

        static double Now => Time.realtimeSinceStartupAsDouble;

        public Tutorial(GameObject owner, RhythmClock clock, TimingTestView view, TestMenu menu)
        {
            this.clock = clock;
            this.view = view;
            this.menu = menu;
            song = owner.AddComponent<AudioSource>();
            song.playOnAwake = false;
            song.spatialBlend = 0f;
            song.clip = Resources.Load<AudioClip>("Music/Tutorial44");
            stage = new TutorialStage(owner.transform);
        }

        string Title => menu.Label(TestMenu.Item.Tutorial);

        public bool IsPlaying => state == State.Playing;

        public bool CanStart => state == State.Ready || state == State.Summary && Now - stateSince >= SummaryLockSeconds;

        public void MoveTo(Vector3 eyes, Quaternion rotation) => stage.MoveTo(eyes, rotation);

        /// <summary>Shows the ready screen.</summary>
        public void Open(double? savedDelayMs)
        {
            delayMs = savedDelayMs;
            SetState(State.Ready);
            stage.Open();
            view.ShowReady(Title, delayMs, menu.OutputLabel);
        }

        public void Close()
        {
            Stop();
            stage.Close();
        }

        /// <summary>Starts the count-in. Returns the log's file name.</summary>
        public string Play()
        {
            judge = new HitJudge(pattern, Bars * pattern.StepsPerBar, FirstAccentBar);
            presses = 0;
            result = null;
            textStale = true;
            frames = new FrameCounter();
            log = PressLog.Open(menu.OutputLabel);
            shift = pattern.StepTime(CountInClicks) + (delayMs ?? 0) / 1000;
            view.Hide();
            stage.ShowPlay(judge, BeatSpots.Shuffle(judge.Beats, new System.Random()));
            SetState(State.Playing);

            clock.StartPattern(pattern, CountInClicks);
            song.PlayScheduled(clock.StartDspTime + pattern.StepTime(CountInClicks));
            return Path.GetFileName(log.FilePath);
        }

        public void Press(bool accent, double eventTime)
        {
            double songTime = clock.SongTimeAt(eventTime);
            log.Write("tutorial_44", presses++, accent ? "accent" : "hit", eventTime, Now, AudioSettings.dspTime,
                songTime, pattern.UnitSeconds);
            Show(judge.Press(accent, songTime - shift));
        }

        /// <summary>Call every frame while open.</summary>
        public void Update()
        {
            if (state == State.Ready) view.AnimateReady((float)((Now - stateSince) / pattern.UnitSeconds));
            if (state == State.Summary && CanStart) view.ShowPlayAgain();
            if (state != State.Playing) return;

            frames.Count();
            double time = clock.SongTime - shift;
            Show(judge.Advance(time));
            if (result != null && Now - resultAt >= ResultSeconds)
            {
                result = null;
                textStale = true;
            }

            int beat = (int)Math.Floor(time / pattern.UnitSeconds);
            if (textStale || beat != shownBeat)
            {
                textStale = false;
                shownBeat = beat;
                stage.ShowTexts(beat, result);
            }
            stage.Animate((float)(time / pattern.UnitSeconds), (float)(Now - resultAt));

            if (time >= pattern.StepTime(judge.Beats) + RingSeconds) Finish();
        }

        /// <summary>Ends the clock, the song and the log. Does nothing unless playing.</summary>
        public void Stop()
        {
            if (state != State.Playing) return;
            clock.Stop();
            song.Stop();
            menu.SetResult(TestMenu.Item.Tutorial, TestResult.StoppedEarly);
            CloseLog("stopped");
            SetState(State.Ready);
        }

        void Show(HitResult? newResult)
        {
            if (newResult == null) return;
            result = newResult;
            resultAt = Now;
            textStale = true;
            stage.React(newResult.Value);
        }

        void Finish()
        {
            clock.Stop(); // the song rings out by itself
            menu.SetResult(TestMenu.Item.Tutorial, TestResult.Good($"{judge.OnBeat} of {judge.Beats}"));
            CloseLog("complete");
            SetState(State.Summary);
            stage.ShowPlay(null, null);
            view.ShowSummary(Title, judge);
        }

        void SetState(State newState)
        {
            state = newState;
            stateSince = Now;
        }

        void CloseLog(string status)
        {
            log.WriteInfo("status", status);
            log.WriteInfo("late_frames", frames.Late, "0");
            log.WriteInfo("frames", frames.Frames, "0");
            log.WriteInfo("skipped_clicks", clock.SkippedClicks, "0");
            log.WriteInfo("delay_ms", delayMs ?? double.NaN, "F3"); // empty when not calibrated
            log.WriteInfo("on_beat", judge.OnBeat, "0");
            foreach (Grade grade in Enum.GetValues(typeof(Grade)))
                log.WriteInfo(grade.ToString().ToLowerInvariant(), judge.Count(grade), "0");
            log.WriteInfo("missed", judge.Misses, "0");
            log.WriteInfo("extra", judge.Extras, "0");
            log.WriteInfo("wrong_button", judge.WrongButtons, "0");
            log.WriteInfo("best_combo", judge.BestCombo, "0");
            log.Dispose();
            log = null;
        }
    }
}
