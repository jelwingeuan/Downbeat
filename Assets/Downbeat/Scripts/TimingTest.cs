using System.IO;
using UnityEngine;

namespace Downbeat
{
    /// <summary>
    /// Headset timing test app. CSV rows are raw: the saved tap delay is only subtracted in the result.
    /// Builds its own world-space UI, so a scene needs nothing more than this component.
    /// </summary>
    public sealed class TimingTest : MonoBehaviour
    {
        const double Bpm = 100;
        const int PressToSoundCount = 50;
        const int FlashCount = 30;
        const double FlashSeconds = 0.1;
        const double BeatStabilitySeconds = 300;
        const int TapCountIn = 4;
        const int TapSkip = 4;
        // 36 scored: with 12, a simulated 20 ms tapper failed the check by chance about 1 time in 5, now 1 in 25.
        const int TapCount = 40;
        const double EndAfterLastClickSeconds = 0.5;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (FindAnyObjectByType<TimingTest>() == null)
                new GameObject(nameof(TimingTest)).AddComponent<TimingTest>();
        }

        readonly TestMenu menu = new TestMenu();
        readonly HoldTimer exitHold = new HoldTimer(1.0);

        HitInput input;
        RhythmClock clock;
        AudioSource beep;
        TimingTestView view;
        PressLog log; // null unless a test is measuring
        string lastLogName;
        bool placed;
        bool viewStale = true;

        TestMenu.Item? running; // null while on the menu
        bool finished;
        bool checkRound; // round 2 of Calibrate
        bool startOnRelease;
        int rows;
        int presses;
        int clickCount;
        int shownStep; // last step whose time SongTime has reached, -1 before step 0
        int startFrame;
        int frames;
        int lateFrames;
        int lateFlashes;
        double refreshHz;
        TapScorer taps;
        PatternSequence patterns;

        // The clock doesn't run in press to sound, so it still has the last test's count.
        int SkippedClicks => running == TestMenu.Item.PressToSound ? 0 : clock.SkippedClicks;

        // Per output. Includes the player's own habit of tapping early, so it is not the hardware delay.
        double SavedDelayMs
        {
            get => PlayerPrefs.GetFloat("TapDelayMs." + menu.OutputLabel);
            set
            {
                PlayerPrefs.SetFloat("TapDelayMs." + menu.OutputLabel, (float)value);
                PlayerPrefs.Save();
            }
        }

        void Awake()
        {
            clock = gameObject.AddComponent<RhythmClock>();

            beep = gameObject.AddComponent<AudioSource>();
            beep.playOnAwake = false;
            beep.spatialBlend = 0f;
            beep.clip = RhythmClock.CreateClick("Beep", 2000f);

            view = new TimingTestView(transform);
            input = new HitInput();
            input.Pressed += OnPress;
        }

        void OnEnable() => input.Enable();
        void OnDisable() => input.Disable();

        void OnDestroy()
        {
            input.Dispose();
            if (log != null) StopEarly();
        }

        void Start() => Place();

        // The audio clock stops while the Quest app sleeps, so no click counts as skipped and the recording has a hole.
        void OnApplicationPause(bool paused)
        {
            if (paused && log != null) ExitToMenu();
        }

        void Update()
        {
            // The head pose may not be tracked yet on the first frames, so place the canvas again once.
            if (!placed && Time.unscaledTime > 1f) Place();

            if (running != null)
            {
                if (exitHold.Update(input.BothHeld, Time.realtimeSinceStartupAsDouble))
                {
                    ExitToMenu();
                }
                else if (startOnRelease && !input.AccentHeld)
                {
                    checkRound = menu.ResultOf(TestMenu.Item.Calibrate) == TestResult.CheckNotRun;
                    StartRun();
                }
                else if (!finished)
                {
                    CountFrame();
                    if (clock.IsRunning) TrackSteps();
                }
            }

            if (!viewStale) return;
            viewStale = false;
            UpdateView();
        }

        void OnPress(bool accent, double eventTime)
        {
            double frameRealtime = Time.realtimeSinceStartupAsDouble;
            double dsp = AudioSettings.dspTime;

            if (running == null)
            {
                if (accent) StartSelected();
                else menu.Next();
                viewStale = true;
                return;
            }

            if (finished)
            {
                // Wait for A's release, and let B cancel it, so A+B in either order only exits.
                startOnRelease = accent && running == TestMenu.Item.Calibrate && !input.BothHeld;
                return;
            }

            // BothHeld: this press is the second half of the exit gesture, not a measured press.
            if (accent || input.BothHeld) return;

            if (running == TestMenu.Item.PressToSound)
            {
                beep.Play(); // deliberately unscheduled: this measures press-to-sound latency
                presses++;
                Log("hit", eventTime, frameRealtime, dsp, double.NaN, double.NaN);
                viewStale = true;
                if (presses >= PressToSoundCount) Finish();
            }
            else if (running == TestMenu.Item.Calibrate && clock.IsRunning)
            {
                double songTime = clock.SongTimeAt(eventTime);
                taps.Add(songTime);
                Log("hit", eventTime, frameRealtime, dsp, songTime, clock.Pattern.UnitSeconds);
                viewStale = true;
            }
        }

        void StartSelected()
        {
            TestMenu.Item? item = menu.Activate();
            if (item == null) return;

            running = item;
            checkRound = false;
            StartRun();
        }

        void StartRun()
        {
            finished = false;
            startOnRelease = false;
            viewStale = true;
            rows = 0;
            presses = 0;
            frames = 0;
            lateFrames = 0;
            lateFlashes = 0;
            startFrame = Time.frameCount;
            float xrHz = PressLog.XrRefreshRate();
            refreshHz = xrHz > 0 ? xrHz : Screen.currentResolution.refreshRateRatio.value;
            log = PressLog.Open(menu.OutputLabel);
            lastLogName = Path.GetFileName(log.FilePath);

            switch (running)
            {
                case TestMenu.Item.SoundToPicture:
                    // Not 60 BPM: 1 s is exactly 72 frames at 72 Hz, so every flash would get the same frame wait.
                    StartClocked(MeterPattern.Quarters("59 BPM", 59, 1), FlashCount);
                    break;
                case TestMenu.Item.BeatStability:
                    StartClocked(MeterPattern.FourFour(Bpm), (int)(BeatStabilitySeconds * Bpm / 60));
                    break;
                case TestMenu.Item.Calibrate:
                    MeterPattern fourFour = MeterPattern.FourFour(Bpm);
                    taps = new TapScorer(fourFour.UnitSeconds, TapCountIn, TapSkip, TapCount);
                    StartClocked(fourFour, TapCountIn + TapCount + 8); // 8 spare beats for missed taps
                    break;
                case TestMenu.Item.PatternCheck:
                    patterns = new PatternSequence("Pattern check",
                        (MeterPattern.FiveEight23(Bpm), 4), (MeterPattern.FiveEight32(Bpm), 4),
                        (MeterPattern.SevenEight223(Bpm), 4), (MeterPattern.SevenEight322(Bpm), 4));
                    StartClocked(patterns.Combined, patterns.TotalSteps);
                    break;
            }
        }

        void StartClocked(MeterPattern pattern, int clicks)
        {
            clickCount = clicks;
            shownStep = -1;
            clock.StartPattern(pattern, clicks);
        }

        void CountFrame()
        {
            if (Time.frameCount <= startFrame + 1) return; // these include the time spent starting the test
            frames++;
            if (TestResult.IsLateFrame(Time.unscaledDeltaTime, refreshHz)) lateFrames++;
        }

        void TrackSteps()
        {
            double frameRealtime = Time.realtimeSinceStartupAsDouble;
            double dsp = AudioSettings.dspTime;
            double songTime = clock.SongTime;
            MeterPattern pattern = clock.Pattern;

            while (shownStep + 1 < clickCount && songTime >= pattern.StepTime(shownStep + 1))
            {
                shownStep++;
                if (running == TestMenu.Item.SoundToPicture &&
                    TestResult.IsLateFrame(songTime - pattern.StepTime(shownStep), refreshHz)) lateFlashes++;
                Log(StepButton(shownStep), frameRealtime, frameRealtime, dsp, songTime, pattern.UnitSeconds);
                // Nothing on screen may follow the beat in Calibrate, or people tap to it, not the sound.
                if (running != TestMenu.Item.Calibrate) viewStale = true;
            }

            if (running == TestMenu.Item.SoundToPicture)
                view.Flash = shownStep >= 0 && songTime < pattern.StepTime(shownStep) + FlashSeconds;

            bool tapsDone = running == TestMenu.Item.Calibrate && taps.IsDone;
            if (tapsDone || songTime >= pattern.StepTime(clickCount - 1) + EndAfterLastClickSeconds) Finish();
        }

        string StepButton(int step)
        {
            switch (running)
            {
                case TestMenu.Item.SoundToPicture: return "flash";
                case TestMenu.Item.PatternCheck: return clock.Pattern.IsAccent(step) ? "accent_click" : "click";
                default: return "click";
            }
        }

        void Finish()
        {
            clock.Stop();
            view.Flash = false;
            finished = true;
            viewStale = true;
            menu.SetResult(running.Value, Judge());
            CloseLog("complete");
        }

        TestResult Judge()
        {
            TestResult bad = TestResult.BadRun(SkippedClicks, lateFrames, frames);
            if (bad != null) return bad;

            switch (running)
            {
                case TestMenu.Item.SoundToPicture:
                    return lateFlashes > 0 ? TestResult.LateFlash : TestResult.Good("Needs video");
                case TestMenu.Item.PatternCheck: return TestResult.Good("Done");
                case TestMenu.Item.Calibrate:
                    if (checkRound) return TestResult.CheckRound(taps.IsDone, taps.StdDevMs, taps.MedianMs - SavedDelayMs);
                    TestResult result = TestResult.DelayRound(taps.IsDone, taps.StdDevMs);
                    if (result == TestResult.CheckNotRun) SavedDelayMs = taps.MedianMs;
                    return result;
                default: return TestResult.Good("Needs recording");
            }
        }

        void ExitToMenu()
        {
            if (!finished)
            {
                clock.Stop();
                view.Flash = false;
                StopEarly();
            }
            startOnRelease = false;
            running = null;
            viewStale = true;
        }

        void StopEarly()
        {
            menu.SetResult(running.Value, TestResult.StoppedEarly);
            CloseLog("stopped");
        }

        void CloseLog(string status)
        {
            log.WriteInfo("status", status);
            log.WriteInfo("late_frames", lateFrames, "0");
            log.WriteInfo("frames", frames, "0");
            log.WriteInfo("skipped_clicks", SkippedClicks, "0");
            if (running == TestMenu.Item.SoundToPicture) log.WriteInfo("late_flashes", lateFlashes, "0");
            if (running == TestMenu.Item.Calibrate)
            {
                log.WriteInfo("median_ms", taps.MedianMs, "F3");
                log.WriteInfo("sd_ms", taps.StdDevMs, "F3");
                if (checkRound || menu.ResultOf(TestMenu.Item.Calibrate) == TestResult.CheckNotRun)
                    log.WriteInfo("saved_delay_ms", SavedDelayMs, "F3");
            }
            log.Dispose();
            log = null;
        }

        void Log(string button, double eventRealtime, double frameRealtime, double dsp, double songTime, double unit) =>
            log.Write(TestName(), rows++, button, eventRealtime, frameRealtime, dsp, songTime, unit);

        string TestName()
        {
            switch (running)
            {
                case TestMenu.Item.PressToSound: return "press_to_sound";
                case TestMenu.Item.SoundToPicture: return "sound_to_picture";
                case TestMenu.Item.BeatStability: return "beat_stability";
                case TestMenu.Item.Calibrate: return checkRound ? "tap_check" : "tap_test";
                case TestMenu.Item.PatternCheck: return "pattern_check";
                default: return running.ToString();
            }
        }

        void UpdateView()
        {
            if (running == null)
            {
                view.ShowMenu(menu, lastLogName);
                return;
            }

            string title = menu.Label(running.Value);
            if (finished)
            {
                ShowResult(title, menu.ResultOf(running.Value));
                return;
            }

            switch (running)
            {
                case TestMenu.Item.PressToSound:
                    view.ShowCount(title, "Press B", PressToSoundCount / 5, presses / 5, presses,
                        $"of {PressToSoundCount} presses", "");
                    break;
                case TestMenu.Item.SoundToPicture:
                    view.ShowBlack($"{title}\nFlash {shownStep + 1} / {FlashCount}");
                    break;
                case TestMenu.Item.BeatStability:
                    int left = (int)(BeatStabilitySeconds - clock.Pattern.StepTime(System.Math.Max(0, shownStep)));
                    view.ShowNumber(title, "Keep the phone recording", $"{left / 60}:{left % 60:00}", "left", null, "");
                    break;
                case TestMenu.Item.Calibrate:
                    view.ShowCount(title, $"Round {(checkRound ? 2 : 1)} of 2\n4 clicks to listen,\nthen tap B",
                        TapCount / 4, taps.Counted / 4, taps.Counted, $"of {TapCount} taps",
                        "Lights follow your taps, not the beat");
                    break;
                case TestMenu.Item.PatternCheck:
                    MeterPattern pattern = patterns.Locate(System.Math.Max(0, shownStep), out int bar, out int step);
                    if (shownStep < 0) view.ShowPattern(pattern, -1, "Get ready");
                    else view.ShowPattern(pattern, step, $"Bar {bar + 1} of 4");
                    break;
            }
        }

        void ShowResult(string title, TestResult result)
        {
            string why = result.IsRedo ? ". " + result.Text : "";
            string late = $"Late frames {lateFrames}";

            if (running == TestMenu.Item.SoundToPicture)
            {
                view.ShowBlack("Done. Stop the phone recording" + why + ".");
                return;
            }

            if (running != TestMenu.Item.Calibrate)
            {
                view.ShowNumber(title, "Test finished" + why, result.IsRedo ? "Redo" : "Done",
                    running == TestMenu.Item.PatternCheck ? "" : "Stop the phone recording.",
                    null, "", $"Skipped clicks {SkippedClicks}", late);
                return;
            }

            string subtitle = (checkRound ? "Check round finished" : "Round 1 finished") + why;
            string again = checkRound ? "Tap again." : "Tap again. Nothing saved.";
            if (!taps.IsDone)
                view.ShowNumber(title, subtitle, "Redo", again, null, "A: run again",
                    $"{taps.Counted} of {TapCount} taps", late);
            else if (checkRound)
                view.ShowNumber(title, subtitle, TestResult.RemainderText(taps.MedianMs - SavedDelayMs),
                    $"left after the fix. Limit is {TestResult.MaxRemainderMs} ms.", result, "A: run again",
                    $"Your delay {SavedDelayMs:+0;-0;0} ms", $"Spread {taps.StdDevMs:0} ms", late);
            else if (!result.IsRedo)
                view.ShowNumber(title, subtitle, $"{taps.MedianMs:+0;-0;0} ms",
                    $"is your delay, saved for {menu.OutputLabel}.", null, "A: check it",
                    $"Spread {taps.StdDevMs:0} ms", late);
            else
            {
                bool uneven = result == TestResult.Uneven;
                string spread = $"Spread {taps.StdDevMs:0.0} ms";
                view.ShowNumber(title, subtitle, "Redo",
                    uneven ? "Too uneven, tap again. Nothing saved." : again, null, "A: run again",
                    uneven ? new[] { spread, $"Limit {TestResult.MaxSpreadMs} ms", late } : new[] { spread, late });
            }
        }

        void Place()
        {
            Camera head = Camera.main;
            Vector3 position = head ? head.transform.position : Vector3.zero;
            Vector3 forward = head ? Vector3.ProjectOnPlane(head.transform.forward, Vector3.up) : Vector3.forward;
            if (forward.sqrMagnitude < 1e-4f) forward = Vector3.forward;
            forward.Normalize();

            view.MoveTo(position + forward * 2f, Quaternion.LookRotation(forward));
            placed = Time.unscaledTime > 1f;
        }
    }
}
