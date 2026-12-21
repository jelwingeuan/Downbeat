using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Downbeat
{
    /// <summary>
    /// Headset timing test app. Measures only: no calibration offset is applied.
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
        const int TapCount = 16;
        const double EndAfterLastClickSeconds = 0.5;
        const string Footer = "\n\n<size=40>Hold A+B (J+K) for 1 s: menu</size>";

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
        Text label;
        Image flash;
        PressLog log;
        string lastLogPath;
        bool placed;

        TestMenu.Item? running; // null while on the menu
        bool finished;
        int rows;
        int presses;
        int clickCount;
        int shownStep; // last step whose time SongTime has reached, -1 before step 0
        TapScorer taps;
        PatternSequence patterns;

        void Awake()
        {
            clock = gameObject.AddComponent<RhythmClock>();
            clock.ClickScheduled += OnClickScheduled;

            beep = gameObject.AddComponent<AudioSource>();
            beep.playOnAwake = false;
            beep.spatialBlend = 0f;
            beep.clip = RhythmClock.CreateClick("Beep", 2000f);

            BuildCanvas();
            input = new HitInput();
            input.Pressed += OnPress;
        }

        void OnEnable() => input.Enable();
        void OnDisable() => input.Disable();

        void OnDestroy()
        {
            input.Dispose();
            log?.Dispose();
        }

        void Start() => Place();

        void Update()
        {
            // The head pose may not be tracked yet on the first frames, so place the text again once.
            if (!placed && Time.unscaledTime > 1f) Place();

            if (running != null)
            {
                if (exitHold.Update(input.BothHeld, Time.realtimeSinceStartupAsDouble))
                {
                    EndTest();
                }
                else if (clock.IsRunning)
                {
                    TrackSteps();
                }
            }

            string text = running == null ? MenuText() : TestText();
            if (text != label.text) label.text = text;
        }

        void OnPress(bool accent, double eventTime)
        {
            double frameRealtime = Time.realtimeSinceStartupAsDouble;
            double dsp = AudioSettings.dspTime;

            if (running == null)
            {
                if (accent) StartSelected();
                else menu.Next();
                return;
            }

            // BothHeld: this press is the second half of the exit gesture, not a measured press.
            if (accent || finished || input.BothHeld) return;

            if (running == TestMenu.Item.PressToSound)
            {
                beep.Play(); // deliberately unscheduled: this measures press-to-sound latency
                presses++;
                Log("hit", eventTime, frameRealtime, dsp, double.NaN, double.NaN);
                if (presses >= PressToSoundCount) Finish();
            }
            else if (running == TestMenu.Item.TapTest && clock.IsRunning)
            {
                double songTime = clock.SongTimeAt(eventTime);
                taps.Add(songTime);
                Log("hit", eventTime, frameRealtime, dsp, songTime, clock.Pattern.UnitSeconds);
            }
        }

        void StartSelected()
        {
            TestMenu.Item? item = menu.Activate();
            if (item == null) return;

            running = item;
            finished = false;
            rows = 0;
            presses = 0;
            log = PressLog.Open(menu.OutputLabel);
            lastLogPath = log.FilePath;

            switch (item)
            {
                case TestMenu.Item.SoundToPicture:
                    StartClocked(MeterPattern.Quarters("1 s", 60, 1), FlashCount);
                    break;
                case TestMenu.Item.BeatStability:
                    StartClocked(MeterPattern.FourFour(Bpm), (int)(BeatStabilitySeconds * Bpm / 60));
                    break;
                case TestMenu.Item.TapTest:
                    MeterPattern fourFour = MeterPattern.FourFour(Bpm);
                    taps = new TapScorer(fourFour.UnitSeconds, TapCountIn, TapSkip, TapCount);
                    StartClocked(fourFour, TapCountIn + TapCount + 4); // 4 spare beats for missed taps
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
            clock.MuteClicks = false;
            clock.StartPattern(pattern);
        }

        void OnClickScheduled(int step, double dspTime)
        {
            if (step >= clickCount - 1) clock.MuteClicks = true; // that was the last click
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
                Log(StepButton(shownStep), frameRealtime, frameRealtime, dsp, songTime, pattern.UnitSeconds);
            }

            if (running == TestMenu.Item.SoundToPicture)
                flash.enabled = shownStep >= 0 && songTime < pattern.StepTime(shownStep) + FlashSeconds;

            bool tapsDone = running == TestMenu.Item.TapTest && taps.IsDone;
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
            flash.enabled = false;
            finished = true;
        }

        void EndTest()
        {
            Finish();
            log.Dispose();
            log = null;
            running = null;
        }

        void Log(string button, double eventRealtime, double frameRealtime, double dsp, double songTime, double unit) =>
            log.Write(TestName(running.Value), rows++, button, eventRealtime, frameRealtime, dsp, songTime, unit);

        static string TestName(TestMenu.Item item)
        {
            switch (item)
            {
                case TestMenu.Item.PressToSound: return "press_to_sound";
                case TestMenu.Item.SoundToPicture: return "sound_to_picture";
                case TestMenu.Item.BeatStability: return "beat_stability";
                case TestMenu.Item.TapTest: return "tap_test";
                case TestMenu.Item.PatternCheck: return "pattern_check";
                default: return item.ToString();
            }
        }

        string MenuText()
        {
            var text = new StringBuilder("<b>DOWNBEAT TIMING TEST</b>\n<size=40>B / J: next     A / K: select</size>\n\n");
            AppendItem(text, TestMenu.Item.Output, $"Output: {menu.OutputLabel}");
            AppendItem(text, TestMenu.Item.PressToSound, "Press to sound");
            AppendItem(text, TestMenu.Item.SoundToPicture, "Sound to picture");
            AppendItem(text, TestMenu.Item.BeatStability, "Beat stability (5 min)");
            AppendItem(text, TestMenu.Item.TapTest, "Tap test");
            AppendItem(text, TestMenu.Item.PatternCheck, "Pattern check");
            if (lastLogPath != null) text.Append($"\n<size=30>Last log: {lastLogPath}</size>");
            return text.ToString();
        }

        void AppendItem(StringBuilder text, TestMenu.Item item, string name) =>
            text.Append(menu.Selected == item ? $"<color=#FFD000>> {name} <</color>\n" : $"{name}\n");

        string TestText()
        {
            string body;
            switch (running)
            {
                case TestMenu.Item.PressToSound:
                    body = $"<b>Press to sound</b>\nPress B / J\n{presses} / {PressToSoundCount}";
                    break;
                case TestMenu.Item.SoundToPicture:
                    body = $"<b>Sound to picture</b>\nFlash {shownStep + 1} / {FlashCount}";
                    break;
                case TestMenu.Item.BeatStability:
                    double left = System.Math.Max(0, BeatStabilitySeconds - System.Math.Max(0, clock.SongTime));
                    body = $"<b>Beat stability</b>\n{(int)left / 60}:{(int)left % 60:00} left";
                    break;
                case TestMenu.Item.TapTest:
                    body = finished
                        ? $"<b>Tap test</b>\nMedian {taps.MedianMs:+0.0;-0.0} ms\nSD {taps.StdDevMs:0.0} ms\n" +
                          $"<size=40>n = {taps.Errors.Count}, negative = early</size>"
                        : shownStep < TapCountIn - 1
                            ? $"<b>Tap test</b>\nCount-in {shownStep + 1}"
                            : $"<b>Tap test</b>\nTap B / J on every beat\n{taps.Counted} / {TapCount}";
                    break;
                case TestMenu.Item.PatternCheck:
                    body = PatternText();
                    break;
                default:
                    body = "";
                    break;
            }

            if (finished && running != TestMenu.Item.TapTest) body += "\nDone";
            return body + Footer;
        }

        string PatternText()
        {
            if (shownStep < 0) return "<b>Pattern check</b>\nGet ready";
            MeterPattern pattern = patterns.Locate(shownStep, out int bar, out int stepInBar);
            var text = new StringBuilder($"<b>{pattern.Name}</b>\nBar {bar + 1} / 4\n\n");
            for (int step = 0; step < pattern.StepsPerBar; step++)
            {
                string number = (step + 1).ToString();
                if (pattern.IsAccent(step)) number = $"<color=#FFD000>{number}</color>";
                text.Append(step == stepInBar && !finished ? $"<size=110><b>{number}</b></size> " : $"{number} ");
            }
            return text.ToString();
        }

        void Place()
        {
            Camera head = Camera.main;
            Vector3 position = head ? head.transform.position : Vector3.zero;
            Vector3 forward = head ? Vector3.ProjectOnPlane(head.transform.forward, Vector3.up) : Vector3.forward;
            if (forward.sqrMagnitude < 1e-4f) forward = Vector3.forward;
            forward.Normalize();

            label.canvas.transform.SetPositionAndRotation(position + forward * 2f, Quaternion.LookRotation(forward));
            placed = Time.unscaledTime > 1f;
        }

        void BuildCanvas()
        {
            var canvasObject = new GameObject("Timing Test Canvas", typeof(Canvas));
            canvasObject.transform.SetParent(transform, false);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)canvasObject.transform;
            rect.sizeDelta = new Vector2(1400, 900);
            rect.localScale = Vector3.one * 0.001f; // 1 unit = 1 mm: 1.4 x 0.9 m at 2 m

            CreateImage(rect, "Background", Color.black);
            flash = CreateImage(rect, "Flash", Color.white);
            flash.enabled = false;

            label = Stretch(new GameObject("Label", typeof(Text)), rect).GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 64; // capitals about 45 mm tall, about 1.3 degrees at 2 m
            label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color(0.85f, 0.85f, 0.85f);
            label.supportRichText = true;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
        }

        static Image CreateImage(RectTransform parent, string name, Color color)
        {
            var image = Stretch(new GameObject(name, typeof(Image)), parent).GetComponent<Image>();
            image.color = color;
            return image;
        }

        static GameObject Stretch(GameObject child, RectTransform parent)
        {
            var rect = (RectTransform)child.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return child;
        }
    }
}
