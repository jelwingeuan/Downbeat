using System.IO;
using UnityEngine;

namespace Downbeat
{
    /// <summary>
    /// The app: menu, Calibrate, and the hand-over to the tutorial. CSV rows are raw: the saved tap delay is only
    /// subtracted in the result. Builds its own world-space UI, so a scene needs nothing more than this component.
    /// </summary>
    public sealed class TimingTest : MonoBehaviour
    {
        const double Bpm = 100;
        const int TapCountIn = 4;
        const int TapSkip = 4;
        // 36 scored: with 12, a simulated 20 ms tapper failed the check by chance about 1 time in 5, now 1 in 25.
        const int TapCount = 40;
        const int ClickCount = TapCountIn + TapCount + 8; // 8 spare beats for missed taps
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
        TimingTestView view;
        Tutorial tutorial;
        PressLog log; // null unless Calibrate is measuring
        string lastLogName;
        bool placed;
        bool viewStale = true;

        TestMenu.Item? running; // null while on the menu
        bool finished; // Calibrate's round
        bool checkRound; // round 2 of Calibrate
        bool startOnRelease;
        int rows;
        int shownStep; // last step whose time SongTime has reached, -1 before step 0
        FrameCounter frames;
        TapScorer taps;

        string DelayKey => "TapDelayMs." + menu.OutputLabel;

        // Per output. Includes the player's own habit of tapping early, so it is not the hardware delay.
        double SavedDelayMs
        {
            get => PlayerPrefs.GetFloat(DelayKey);
            set
            {
                PlayerPrefs.SetFloat(DelayKey, (float)value);
                PlayerPrefs.Save();
            }
        }

        // Null tells "never calibrated" from a saved 0.
        double? DelayIfSaved => PlayerPrefs.HasKey(DelayKey) ? SavedDelayMs : (double?)null;

        void Awake()
        {
            clock = gameObject.AddComponent<RhythmClock>();
            view = new TimingTestView(transform);
            tutorial = new Tutorial(gameObject, clock, view, menu);
            input = new HitInput();
            input.Pressed += OnPress;
        }

        void OnEnable() => input.Enable();
        void OnDisable() => input.Disable();

        void OnDestroy()
        {
            input.Dispose();
            if (log != null) StopEarly();
            tutorial.Stop();
        }

        void Start() => Place();

        // The audio clock stops while the Quest app sleeps, so no click counts as skipped and the recording has a hole.
        void OnApplicationPause(bool paused)
        {
            if (paused && (log != null || tutorial.IsPlaying)) ExitToMenu();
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
                    startOnRelease = false;
                    if (running == TestMenu.Item.Tutorial)
                    {
                        lastLogName = tutorial.Play();
                    }
                    else
                    {
                        checkRound = menu.ResultOf(TestMenu.Item.Calibrate) == TestResult.CheckNotRun;
                        StartRun();
                    }
                }
                else if (running == TestMenu.Item.Tutorial)
                {
                    tutorial.Update();
                }
                else if (!finished)
                {
                    frames.Count();
                    TrackSteps();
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

            // Wait for A's release, and let B cancel it, so A+B in either order only exits.
            bool start = accent && !input.BothHeld;
            if (running == TestMenu.Item.Tutorial)
            {
                if (tutorial.IsPlaying) tutorial.Press(accent, eventTime);
                else startOnRelease = start && tutorial.CanStart;
                return;
            }
            if (finished)
            {
                startOnRelease = start;
                return;
            }

            // BothHeld: this press is the second half of the exit gesture, not a measured press.
            if (accent || input.BothHeld) return;

            double songTime = clock.SongTimeAt(eventTime);
            taps.Add(songTime);
            Log("hit", eventTime, frameRealtime, dsp, songTime);
            viewStale = true;
        }

        void StartSelected()
        {
            TestMenu.Item? item = menu.Activate();
            if (item == null) return;

            running = item;
            if (item == TestMenu.Item.Tutorial)
            {
                tutorial.Open(DelayIfSaved);
                return;
            }
            checkRound = false;
            StartRun();
        }

        void StartRun()
        {
            finished = false;
            viewStale = true;
            rows = 0;
            shownStep = -1;
            frames = new FrameCounter();
            log = PressLog.Open(menu.OutputLabel);
            lastLogName = Path.GetFileName(log.FilePath);

            MeterPattern fourFour = MeterPattern.FourFour(Bpm);
            taps = new TapScorer(fourFour.UnitSeconds, TapCountIn, TapSkip, TapCount);
            clock.StartPattern(fourFour, ClickCount);
        }

        void TrackSteps()
        {
            double frameRealtime = Time.realtimeSinceStartupAsDouble;
            double dsp = AudioSettings.dspTime;
            double songTime = clock.SongTime;
            MeterPattern pattern = clock.Pattern;

            while (shownStep + 1 < ClickCount && songTime >= pattern.StepTime(shownStep + 1))
            {
                shownStep++;
                // Only logged: nothing on screen may follow the beat, or people tap to it, not the sound.
                Log("click", frameRealtime, frameRealtime, dsp, songTime);
            }

            if (taps.IsDone || songTime >= pattern.StepTime(ClickCount - 1) + EndAfterLastClickSeconds) Finish();
        }

        void Finish()
        {
            clock.Stop();
            finished = true;
            viewStale = true;
            menu.SetResult(running.Value, Judge());
            CloseLog("complete");
        }

        TestResult Judge()
        {
            TestResult bad = TestResult.BadRun(clock.SkippedClicks, frames.Late, frames.Frames);
            if (bad != null) return bad;

            if (checkRound) return TestResult.CheckRound(taps.IsDone, taps.StdDevMs, taps.MedianMs - SavedDelayMs);
            TestResult result = TestResult.DelayRound(taps.IsDone, taps.StdDevMs);
            if (result == TestResult.CheckNotRun) SavedDelayMs = taps.MedianMs;
            return result;
        }

        void ExitToMenu()
        {
            if (running == TestMenu.Item.Tutorial)
            {
                tutorial.Close();
            }
            else if (!finished)
            {
                clock.Stop();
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
            log.WriteInfo("late_frames", frames.Late, "0");
            log.WriteInfo("frames", frames.Frames, "0");
            log.WriteInfo("skipped_clicks", clock.SkippedClicks, "0");
            log.WriteInfo("median_ms", taps.MedianMs, "F3");
            log.WriteInfo("sd_ms", taps.StdDevMs, "F3");
            if (checkRound || menu.ResultOf(TestMenu.Item.Calibrate) == TestResult.CheckNotRun)
                log.WriteInfo("saved_delay_ms", SavedDelayMs, "F3");
            log.Dispose();
            log = null;
        }

        void Log(string button, double eventRealtime, double frameRealtime, double dsp, double songTime) =>
            log.Write(checkRound ? "tap_check" : "tap_test", rows++, button, eventRealtime, frameRealtime, dsp,
                songTime, clock.Pattern.UnitSeconds);

        void UpdateView()
        {
            if (running == null)
            {
                view.ShowMenu(menu, DelayIfSaved, lastLogName);
                return;
            }
            if (running == TestMenu.Item.Tutorial) return; // it draws itself

            string title = menu.Label(running.Value);
            if (finished)
                ShowResult(title, menu.ResultOf(running.Value));
            else
                view.ShowCount(title, $"Round {(checkRound ? 2 : 1)} of 2\n4 clicks to listen,\nthen tap B",
                    TapCount / 4, taps.Counted / 4, taps.Counted, $"of {TapCount} taps",
                    "Lights follow your taps, not the beat");
        }

        void ShowResult(string title, TestResult result)
        {
            string why = result.IsRedo ? ". " + result.Text : "";
            string late = $"Late frames {frames.Late}";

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

            Quaternion rotation = Quaternion.LookRotation(forward);
            view.MoveTo(position + forward * 2f, rotation);
            tutorial.MoveTo(position, rotation);
            placed = Time.unscaledTime > 1f;
        }
    }
}
