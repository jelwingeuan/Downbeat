using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Downbeat
{
    /// <summary>
    /// Builds the panel's world-space canvas and draws its screens: menu, Calibrate, and the tutorial's ready and
    /// summary screens. Positions are canvas units (1 mm) right and down from the top-left corner. Text is placed by
    /// its baseline.
    /// </summary>
    public sealed class TimingTestView
    {
        const float Width = 1400f;
        const float Height = 900f;
        const float WheelY = 430f;
        const float CountRadius = 300f;
        const int MaxSegments = 16;
        const int SummaryRows = 12;

        internal static readonly Color White = new Color32(0xfb, 0xf3, 0xff, 0xff);
        internal static readonly Color Dim = new Color32(0xc9, 0xb3, 0xe6, 0xff);
        internal static readonly Color Violet = new Color32(0xa9, 0x4b, 0xff, 0xff);
        internal static readonly Color Magenta = new Color32(0xff, 0x4f, 0xe0, 0xff);
        internal static readonly Color Amber = new Color32(0xff, 0xa2, 0x29, 0xff);
        internal static readonly Color Red = new Color32(0xff, 0x7a, 0x7a, 0xff);
        internal static readonly Color SegmentOff = new Color32(0x22, 0x10, 0x3a, 0xff);
        static readonly Color BoxFill = new Color32(0x1b, 0x0b, 0x31, 0xff);
        static readonly Color BoxLine = new Color32(0x7a, 0x35, 0xc4, 0xff);
        static readonly Color SelectedFill = new Color32(0x3b, 0x1a, 0x05, 0xff);
        static readonly Color RowResult = new Color32(0xdc, 0xc6, 0xf7, 0xff);

        // Each is darker than the one before, and none is the beats' violet or the accents' amber.
        static readonly Color[] GradeColors =
        {
            new Color32(0xea, 0xff, 0xf6, 0xff), new Color32(0x7f, 0xf0, 0xff, 0xff), new Color32(0x4f, 0xdc, 0x6e, 0xff),
            new Color32(0xb5, 0xb8, 0x3a, 0xff), new Color32(0xff, 0x6a, 0x5e, 0xff), new Color32(0xd6, 0x3a, 0x4c, 0xff),
        };
        static readonly Color NotGraded = new Color32(0x8d, 0x84, 0xa6, 0xff); // misses and extra hits

        internal static TMP_FontAsset Bold => Resources.Load<TMP_FontAsset>("Fonts/BarlowCondensed-Bold SDF");
        internal static TMP_FontAsset Medium => Resources.Load<TMP_FontAsset>("Fonts/BarlowCondensed-Medium SDF");

        readonly RectTransform canvas;
        readonly TMP_Text title, subtitle, footLeft, footRight;
        readonly RectTransform menuGroup, wheelGroup, numberGroup, readyGroup, summaryGroup;

        readonly Image[] rowFills = new Image[TestMenu.Items.Length];
        readonly Image[] rowLines = new Image[TestMenu.Items.Length];
        readonly TMP_Text[] rowNames = new TMP_Text[TestMenu.Items.Length];
        readonly TMP_Text[] rowResults = new TMP_Text[TestMenu.Items.Length];

        readonly RectTransform wheel;
        readonly Image[] segments = new Image[MaxSegments];
        readonly TMP_Text centre, centreNote;

        readonly TMP_Text number, line, badge;
        readonly Image badgeFill, badgeLine;
        readonly TMP_Text[] stats = new TMP_Text[3];

        readonly BeatRing demoRing;
        readonly TMP_Text delayNote;

        readonly TMP_Text score, scoreNote;
        readonly TMP_Text[] rowLabels = new TMP_Text[SummaryRows];
        readonly TMP_Text[] rowValues = new TMP_Text[SummaryRows];

        public TimingTestView(Transform parent)
        {
            canvas = AddCanvas(parent, "Timing Test Canvas", Width, Height); // 1.4 x 0.9 m at 2 m
            AddImage(canvas, "Backdrop", Width / 2, Height / 2, Width, Height);
            title = AddText(canvas, 80, 130, 76, Bold, White);
            subtitle = AddText(canvas, 80, 186, 46, Medium, Dim);
            footLeft = AddText(canvas, 80, 836, 42, Medium, Dim);
            footRight = AddText(canvas, 1320, 836, 42, Medium, Dim, 1);

            menuGroup = AddScreen("Menu");
            for (int i = 0; i < rowNames.Length; i++)
            {
                float y = 225 + i * 150;
                (rowFills[i], rowLines[i]) = AddBox(menuGroup, 650, y, 670, 110);
                rowNames[i] = AddText(menuGroup, 690, y + 75, 58, Bold, White);
                rowResults[i] = AddText(menuGroup, 1286, y + 71, 46, Bold, RowResult, 1);
            }

            wheelGroup = AddScreen("Wheel");
            wheel = AddImage(wheelGroup, "WheelBase", 0, 0, 0, 0).rectTransform;
            for (int i = 0; i < MaxSegments; i++) segments[i] = AddRing(wheel, "WheelBand");
            centre = AddText(wheelGroup, 0, 0, 0, Bold, White, 0.5f);
            centreNote = AddText(wheelGroup, 0, 0, 0, Medium, Dim, 0.5f);

            numberGroup = AddScreen("Number");
            number = AddText(numberGroup, 80, 500, 300, Bold, White);
            number.enableAutoSizing = true;
            number.fontSizeMin = 40;
            number.fontSizeMax = 300;
            line = AddText(numberGroup, 84, 572, 54, Medium, Dim);
            (badgeFill, badgeLine) = AddBox(numberGroup, 900, 330, 360, 150);
            badgeFill.color = BoxFill;
            badge = AddText(badgeFill.rectTransform, 200, 130, 120, Bold, White, 0.5f);
            for (int i = 0; i < stats.Length; i++)
                stats[i] = AddText(numberGroup, new[] { 84, 600, 980 }[i], 692, 54, Bold, White);

            readyGroup = AddScreen("Ready");
            demoRing = new BeatRing(readyGroup, 300, 460, 0, 190);
            AddText(readyGroup, 570, 270, 50, Bold, White).text =
                "Count 1 2 3 4. One press per beat.\nPress when the ring closes on the circle.";
            AddText(readyGroup, 570, 430, 50, Bold, White).text =
                "B = Hit\nFrom bar 5: <color=#ffa229>A = Accent</color> on beat 1,\nthe strong beat.";
            delayNote = AddText(readyGroup, 570, 650, 46, Medium, Dim);

            summaryGroup = AddScreen("Summary");
            score = AddText(summaryGroup, 80, 380, 200, Bold, White);
            scoreNote = AddText(summaryGroup, 84, 446, 50, Medium, Dim);
            scoreNote.text = "on the beat, right button";
            for (int i = 0; i < SummaryRows; i++)
            {
                bool left = i < 4;
                float y = left ? 533 + i * 73 : 182 + (i - 4) * 81.5f;
                rowLabels[i] = AddText(summaryGroup, left ? 84 : 820, y, 52, Bold, White);
                rowValues[i] = AddText(summaryGroup, left ? 640 : 1300, y, 52, Bold, White, 1);
            }
        }

        public void MoveTo(Vector3 position, Quaternion rotation) => canvas.SetPositionAndRotation(position, rotation);

        /// <summary>Until the next Show call.</summary>
        public void Hide() => canvas.gameObject.SetActive(false);

        /// <param name="savedDelayMs">Null when not calibrated on this output.</param>
        public void ShowMenu(TestMenu menu, double? savedDelayMs, string lastLog)
        {
            Begin("", "", "B: next     A: select", lastLog == null ? "" : $"<size=30>Last log: {lastLog}</size>",
                menuGroup, wheelGroup);

            foreach (TestMenu.Item item in TestMenu.Items)
            {
                int row = (int)item;
                bool selected = item == menu.Selected;
                rowFills[row].color = selected ? SelectedFill : BoxFill;
                rowLines[row].color = selected ? Amber : BoxLine;
                rowNames[row].color = selected ? Amber : White;
                rowNames[row].text = menu.Label(item);
                if (item == TestMenu.Item.Output) continue;

                TestResult result = menu.ResultOf(item);
                rowResults[row].color = result.IsRedo ? Red : selected ? Amber : RowResult;
                rowResults[row].text = item == TestMenu.Item.Calibrate && result == TestResult.NotRun && savedDelayMs != null
                    ? $"Saved {savedDelayMs:+0;-0;0} ms" : result.Text;
            }

            // One bar of 4/4.
            LayOutWheel(335, 235, 4);
            for (int i = 0; i < 4; i++) segments[i].color = i == 0 ? Amber : SegmentOff;
            Set(centre, 335, 468, 110, "4/4");
            Set(centreNote, 335, 490, 42, "");
        }

        /// <summary>A wheel that fills with presses, never with beats.</summary>
        public void ShowCount(string titleText, string subtitleText, int segmentCount, int lit, int count,
            string note, string footer)
        {
            Begin(titleText, subtitleText, null, footer, wheelGroup);
            LayOutWheel(700, CountRadius, segmentCount);
            for (int i = 0; i < segmentCount; i++) segments[i].color = i < lit ? Violet : SegmentOff;
            Set(centre, 700, 455, 180, count.ToString());
            Set(centreNote, 700, 512, 48, note);
        }

        /// <param name="verdict">Adds a PASS or REDO box. Null for none.</param>
        public void ShowNumber(string titleText, string subtitleText, string big, string under, TestResult verdict,
            string footer, params string[] statTexts)
        {
            Begin(titleText, subtitleText, null, footer, numberGroup);
            number.rectTransform.sizeDelta = new Vector2(verdict == null ? 1240 : 760, 600);
            number.text = big;
            line.text = under;
            badgeFill.gameObject.SetActive(verdict != null);
            badgeLine.gameObject.SetActive(verdict != null);
            if (verdict != null)
            {
                badge.text = verdict.IsGood ? "PASS" : "REDO";
                badgeLine.color = verdict.IsGood ? Magenta : Red;
            }
            for (int i = 0; i < stats.Length; i++) stats[i].text = i < statTexts.Length ? statTexts[i] : "";
        }

        /// <param name="delayMs">Null when not calibrated.</param>
        public void ShowReady(string titleText, double? delayMs, string output)
        {
            Begin(titleText, "", null, "A: start", readyGroup);
            delayNote.color = delayMs == null ? Red : Dim;
            delayNote.text = delayMs == null
                ? "Not calibrated. Good hits may show as Late.\nRun Calibrate first."
                : $"Your delay {delayMs:+0;-0;0} ms ({output})";
        }

        /// <summary>Closes the ready screen's ring over and over, silently. Call every frame.</summary>
        /// <param name="time">In beats since the screen opened.</param>
        public void AnimateReady(float time) => demoRing.Draw(1, time % 4 - BeatRing.LeadBeats, false);

        public void ShowSummary(string titleText, HitJudge judge)
        {
            Begin(titleText, "Finished", null, "", summaryGroup);
            score.text = $"{judge.OnBeat} / {judge.Beats}";

            int row = 0;
            void Row(string label, object value, Color color)
            {
                rowLabels[row].text = label;
                rowLabels[row].color = color;
                rowValues[row++].text = value.ToString();
            }
            Row("Hits", $"{judge.HitsRight} / {judge.HitBeats}", White);
            Row("Accents", $"{judge.AccentsRight} / {judge.AccentBeats}", White);
            Row("Best combo", judge.BestCombo, White);
            Row("Timing", judge.Lean, White);
            for (Grade grade = Grade.Perfect; grade <= Grade.Terrible; grade++)
                Row(grade.ToString(), judge.Count(grade), GradeColors[(int)grade]);
            Row("Missed", judge.Misses, NotGraded);
            Row("Extra hits", judge.Extras, NotGraded);
        }

        /// <summary>Adds the restart button to the summary.</summary>
        public void ShowPlayAgain() => footRight.text = "A: play again";

        internal static Color ColorOf(HitResult result) =>
            result.Kind == HitKind.Graded ? GradeColors[(int)result.Grade] : NotGraded;

        internal static string WordOf(HitResult result) =>
            result.Kind == HitKind.Graded ? result.Grade.ToString().ToUpperInvariant()
            : result.Kind == HitKind.Miss ? "MISS" : "EXTRA HIT";

        internal static string NoteOf(HitResult result) =>
            result.Kind != HitKind.Graded ? ""
            : result.WrongButton ? "Wrong button"
            : result.Grade == Grade.Perfect ? ""
            : result.Error < 0 ? "Early" : "Late";

        void Begin(string titleText, string subtitleText, string left, string right, params RectTransform[] visible)
        {
            canvas.gameObject.SetActive(true);
            title.text = titleText;
            subtitle.text = subtitleText;
            footLeft.text = left ?? "Hold A+B: menu";
            footRight.text = right;
            foreach (RectTransform group in new[] { menuGroup, wheelGroup, numberGroup, readyGroup, summaryGroup })
                group.gameObject.SetActive(Array.IndexOf(visible, group) >= 0);
        }

        void LayOutWheel(float x, float radius, int count)
        {
            // The outer ring's radius is 470 of the texture's 512 px.
            Place(wheel, x, WheelY, radius * 2 * 512 / 470, radius * 2 * 512 / 470);
            float gap = count > 8 ? 0.0029f : 0.0048f;
            for (int i = 0; i < MaxSegments; i++)
            {
                segments[i].enabled = i < count;
                if (i < count) Arc(segments[i], (i - 0.5f) / count + gap, (i + 0.5f) / count - gap);
            }
        }

        /// <summary>from and to are turns clockwise from the top.</summary>
        static void Arc(Image ring, float from, float to)
        {
            ring.fillAmount = to - from;
            ring.rectTransform.localRotation = Quaternion.Euler(0, 0, -360 * from);
        }

        static void Set(TMP_Text text, float x, float baseline, float size, string value)
        {
            text.rectTransform.anchoredPosition = new Vector2(x, -baseline);
            text.fontSize = size;
            text.text = value;
        }

        static Sprite LoadSprite(string name) => Resources.Load<Sprite>("Textures/" + name);

        RectTransform AddScreen(string name)
        {
            RectTransform rect = AddGroup(canvas, name, Width / 2, Height / 2);
            rect.sizeDelta = canvas.sizeDelta;
            return rect;
        }

        /// <summary>A world-space canvas in mm. With no size, positions count from its middle.</summary>
        internal static RectTransform AddCanvas(Transform parent, string name, float width, float height)
        {
            var canvas = new GameObject(name, typeof(Canvas)).GetComponent<Canvas>();
            canvas.transform.SetParent(parent, false);
            canvas.renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)canvas.transform;
            rect.sizeDelta = new Vector2(width, height);
            rect.localScale = Vector3.one * 0.001f;
            return rect;
        }

        /// <summary>An empty of no size, so its children's positions count from it.</summary>
        internal static RectTransform AddGroup(RectTransform parent, string name, float x, float y)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            Place(rect, x, y, 0, 0);
            return rect;
        }

        internal static Image AddImage(RectTransform parent, string sprite, float x, float y, float width, float height)
        {
            var image = new GameObject(sprite ?? "Fill", typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            if (sprite != null) image.sprite = LoadSprite(sprite);
            Place(image.rectTransform, x, y, width, height);
            return image;
        }

        static Image AddRing(RectTransform parent, string sprite)
        {
            Image ring = AddImage(parent, sprite, 0, 0, 0, 0);
            ring.rectTransform.anchorMin = Vector2.zero;
            ring.rectTransform.anchorMax = Vector2.one;
            ring.rectTransform.anchoredPosition = Vector2.zero;
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            return ring;
        }

        static (Image fill, Image line) AddBox(RectTransform parent, float x, float y, float width, float height)
        {
            Image Add(string sprite)
            {
                // The box is inset 20 px on every side of its texture, to leave room for the glow.
                Image image = AddImage(parent, sprite, x + width / 2, y + height / 2, width + 40, height + 40);
                image.type = Image.Type.Sliced;
                return image;
            }
            return (Add("BoxFill"), Add("BoxLine"));
        }

        /// <param name="alignX">0 left, 0.5 centre, 1 right of x.</param>
        internal static TMP_Text AddText(RectTransform parent, float x, float baseline, float size, TMP_FontAsset font,
            Color color, float alignX = 0)
        {
            var text = new GameObject("Text", typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            text.transform.SetParent(parent, false);
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.alignment = alignX == 0 ? TextAlignmentOptions.BaselineLeft
                : alignX == 1 ? TextAlignmentOptions.BaselineRight : TextAlignmentOptions.Baseline;
            text.rectTransform.pivot = new Vector2(alignX, 0.5f); // baseline alignment uses the rect's middle
            Place(text.rectTransform, x, baseline, 1240, 100);
            return text;
        }

        static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
