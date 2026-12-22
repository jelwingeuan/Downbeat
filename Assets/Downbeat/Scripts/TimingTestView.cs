using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Downbeat
{
    /// <summary>
    /// Builds the timing test's world-space canvas and draws its screens. Positions are canvas units
    /// (1 mm) right and down from the top-left corner. Text is placed by its baseline.
    /// </summary>
    public sealed class TimingTestView
    {
        const float Width = 1400f;
        const float Height = 900f;
        const float WheelY = 430f;
        const float CountRadius = 300f;
        const float PatternRadius = 280f;
        const int MaxSegments = 16;
        const int MaxBeats = 7;
        const int MaxGroups = 3;

        static readonly Color White = new Color32(0xfb, 0xf3, 0xff, 0xff);
        static readonly Color Dim = new Color32(0xc9, 0xb3, 0xe6, 0xff);
        static readonly Color Violet = new Color32(0xa9, 0x4b, 0xff, 0xff);
        static readonly Color Magenta = new Color32(0xff, 0x4f, 0xe0, 0xff);
        static readonly Color Amber = new Color32(0xff, 0xa2, 0x29, 0xff);
        static readonly Color Red = new Color32(0xff, 0x7a, 0x7a, 0xff);
        static readonly Color SegmentOff = new Color32(0x22, 0x10, 0x3a, 0xff);
        static readonly Color AccentOff = new Color32(0x4a, 0x25, 0x08, 0xff);
        static readonly Color NumberOff = new Color32(0xe9, 0xd8, 0xff, 0xff);
        static readonly Color NumberLit = new Color32(0x1a, 0x07, 0x30, 0xff);
        static readonly Color BoxFill = new Color32(0x1b, 0x0b, 0x31, 0xff);
        static readonly Color BoxLine = new Color32(0x7a, 0x35, 0xc4, 0xff);
        static readonly Color SelectedFill = new Color32(0x3b, 0x1a, 0x05, 0xff);
        static readonly Color RowResult = new Color32(0xdc, 0xc6, 0xf7, 0xff);

        readonly TMP_FontAsset bold = Resources.Load<TMP_FontAsset>("Fonts/BarlowCondensed-Bold SDF");
        readonly TMP_FontAsset medium = Resources.Load<TMP_FontAsset>("Fonts/BarlowCondensed-Medium SDF");
        readonly Sprite backdrop = LoadSprite("Backdrop");

        readonly RectTransform canvas;
        readonly Image background, flash;
        readonly TMP_Text title, subtitle, footLeft, footRight;
        readonly RectTransform menuGroup, wheelGroup, patternGroup, numberGroup;

        readonly Image[] rowFills = new Image[TestMenu.Items.Length];
        readonly Image[] rowLines = new Image[TestMenu.Items.Length];
        readonly TMP_Text[] rowNames = new TMP_Text[TestMenu.Items.Length];
        readonly TMP_Text[] rowResults = new TMP_Text[TestMenu.Items.Length];

        readonly RectTransform wheel;
        readonly Image[] segments = new Image[MaxSegments];
        readonly TMP_Text centre, centreNote;

        readonly Image[] accentInsides = new Image[MaxBeats]; // leaves an amber outline on unlit accents
        readonly TMP_Text[] beats = new TMP_Text[MaxBeats];
        readonly Image[] arcs = new Image[MaxGroups];
        readonly TMP_Text[] groupSizes = new TMP_Text[MaxGroups];

        readonly TMP_Text number, line, badge;
        readonly Image badgeFill, badgeLine;
        readonly TMP_Text[] stats = new TMP_Text[3];

        public TimingTestView(Transform parent)
        {
            var canvasObject = new GameObject("Timing Test Canvas", typeof(Canvas));
            canvasObject.transform.SetParent(parent, false);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            canvas = (RectTransform)canvasObject.transform;
            canvas.sizeDelta = new Vector2(Width, Height);
            canvas.localScale = Vector3.one * 0.001f; // 1 unit = 1 mm: 1.4 x 0.9 m at 2 m

            background = AddImage(canvas, null, Width / 2, Height / 2, Width, Height);
            flash = AddImage(canvas, null, Width / 2, Height / 2, Width, Height);
            flash.enabled = false;
            title = AddText(canvas, 80, 130, 76, bold, White);
            subtitle = AddText(canvas, 80, 186, 46, medium, Dim);
            footLeft = AddText(canvas, 80, 836, 42, medium, Dim);
            footRight = AddText(canvas, 1320, 836, 42, medium, Dim, 1);

            menuGroup = AddGroup("Menu");
            for (int i = 0; i < rowNames.Length; i++)
            {
                float y = 86 + i * 112;
                (rowFills[i], rowLines[i]) = AddBox(menuGroup, 650, y, 670, 88);
                rowNames[i] = AddText(menuGroup, 686, y + 61, 52, bold, White);
                rowResults[i] = AddText(menuGroup, 1290, y + 58, 42, bold, RowResult, 1);
            }

            wheelGroup = AddGroup("Wheel");
            wheel = AddImage(wheelGroup, "WheelBase", 0, 0, 0, 0).rectTransform;
            for (int i = 0; i < MaxSegments; i++) segments[i] = AddRing(wheel, "WheelBand");
            centre = AddText(wheelGroup, 0, 0, 0, bold, White, 0.5f);
            centreNote = AddText(wheelGroup, 0, 0, 0, medium, Dim, 0.5f);

            patternGroup = AddGroup("Pattern");
            RectTransform inside = AddGroup("Accent insides", patternGroup);
            SetWheelSize(inside, 700, PatternRadius);
            for (int i = 0; i < MaxBeats; i++)
            {
                accentInsides[i] = AddRing(inside, "WheelBandInner");
                accentInsides[i].color = AccentOff;
                beats[i] = AddText(patternGroup, 0, 0, 58, bold, White, 0.5f);
            }
            float arcSize = (PatternRadius + 34) * 2 * 512 / 480; // the ring's radius is 480 of 512 px
            RectTransform outside = AddGroup("Groups", patternGroup);
            Place(outside, 700, WheelY, arcSize, arcSize);
            for (int i = 0; i < MaxGroups; i++)
            {
                arcs[i] = AddRing(outside, "GroupArc");
                arcs[i].color = Magenta;
                groupSizes[i] = AddText(patternGroup, 0, 0, 84, bold, Magenta, 0.5f);
            }

            numberGroup = AddGroup("Number");
            number = AddText(numberGroup, 80, 500, 300, bold, White);
            number.enableAutoSizing = true;
            number.fontSizeMin = 40;
            number.fontSizeMax = 300;
            line = AddText(numberGroup, 84, 572, 54, medium, Dim);
            (badgeFill, badgeLine) = AddBox(numberGroup, 900, 330, 360, 150);
            badgeFill.color = BoxFill;
            badge = AddText(badgeFill.rectTransform, 200, 130, 120, bold, White, 0.5f);
            for (int i = 0; i < stats.Length; i++)
                stats[i] = AddText(numberGroup, new[] { 84, 600, 980 }[i], 692, 54, bold, White);
        }

        /// <summary>Full white over the whole canvas, under the text.</summary>
        public bool Flash { set => flash.enabled = value; }

        public void MoveTo(Vector3 position, Quaternion rotation) => canvas.SetPositionAndRotation(position, rotation);

        public void ShowMenu(TestMenu menu, string lastLog)
        {
            Begin("", "", "B: next     A: select", lastLog == null ? "" : $"<size=30>Last log: {lastLog}</size>",
                menuGroup, wheelGroup);

            int good = 0;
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
                rowResults[row].text = result.Text;
                segments[row - 1].color = result.IsGood ? Violet : SegmentOff;
                if (result.IsGood) good++;
            }

            int tests = TestMenu.Items.Length - 1;
            LayOutWheel(335, 235, tests);
            Set(centre, 335, 440, 110, $"{good} / {tests}");
            Set(centreNote, 335, 490, 42, "tests done");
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

        /// <param name="lit">Step in the bar, or -1 for none.</param>
        public void ShowPattern(MeterPattern pattern, int lit, string subtitleText)
        {
            string meter = $"{pattern.StepsPerBar}/8";
            Begin(meter, subtitleText, null, "Amber: accent", wheelGroup, patternGroup);
            int steps = pattern.StepsPerBar;
            LayOutWheel(700, PatternRadius, steps);
            Set(centre, 700, 452, 96, meter);
            Set(centreNote, 700, 506, 48, string.Join("+", pattern.Groups));

            for (int i = 0; i < MaxBeats; i++)
            {
                accentInsides[i].enabled = i < steps && i != lit && pattern.IsAccent(i);
                beats[i].enabled = i < steps;
                if (i >= steps) continue;

                bool accent = pattern.IsAccent(i);
                segments[i].color = accent ? Amber : i == lit ? Violet : SegmentOff;
                Arc(accentInsides[i], (i - 0.5f) / steps + 0.0078f, (i + 0.5f) / steps - 0.0078f);
                Vector2 at = OnWheel(PatternRadius * 0.81f - 5, (float)i / steps);
                beats[i].color = i == lit ? NumberLit : accent ? Amber : NumberOff;
                Set(beats[i], at.x, at.y + 20, 58, (i + 1).ToString());
            }

            int first = 0;
            for (int i = 0; i < MaxGroups; i++)
            {
                bool used = i < pattern.Groups.Count;
                arcs[i].enabled = groupSizes[i].enabled = used;
                if (!used) continue;

                int size = pattern.Groups[i];
                float from = (first - 0.42f) / steps, to = (first + size - 0.58f) / steps;
                Arc(arcs[i], from, to);
                Vector2 at = OnWheel(PatternRadius + 84, (from + to) / 2);
                Set(groupSizes[i], at.x, at.y + 28, 84, size.ToString());
                first += size;
            }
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

        /// <summary>Plain black behind the flash.</summary>
        public void ShowBlack(string text) => Begin("", text, null, "");

        void Begin(string titleText, string subtitleText, string left, string right, params RectTransform[] visible)
        {
            bool black = visible.Length == 0;
            background.sprite = black ? null : backdrop;
            background.color = black ? Color.black : Color.white;
            title.text = titleText;
            subtitle.text = subtitleText;
            footLeft.text = left ?? "Hold A+B: menu";
            footRight.text = right;
            foreach (RectTransform group in new[] { menuGroup, wheelGroup, patternGroup, numberGroup })
                group.gameObject.SetActive(Array.IndexOf(visible, group) >= 0);
        }

        void LayOutWheel(float x, float radius, int count)
        {
            SetWheelSize(wheel, x, radius);
            float gap = count > 8 ? 0.0029f : 0.0048f;
            for (int i = 0; i < MaxSegments; i++)
            {
                segments[i].enabled = i < count;
                if (i < count) Arc(segments[i], (i - 0.5f) / count + gap, (i + 0.5f) / count - gap);
            }
        }

        // The outer ring's radius is 470 of the texture's 512 px.
        static void SetWheelSize(RectTransform rect, float x, float radius) =>
            Place(rect, x, WheelY, radius * 2 * 512 / 470, radius * 2 * 512 / 470);

        /// <summary>from and to are turns clockwise from the top.</summary>
        static void Arc(Image ring, float from, float to)
        {
            ring.fillAmount = to - from;
            ring.rectTransform.localRotation = Quaternion.Euler(0, 0, -360 * from);
        }

        static Vector2 OnWheel(float radius, float turns) => new Vector2(
            700 + radius * Mathf.Sin(turns * 2 * Mathf.PI), WheelY - radius * Mathf.Cos(turns * 2 * Mathf.PI));

        static void Set(TMP_Text text, float x, float baseline, float size, string value)
        {
            text.rectTransform.anchoredPosition = new Vector2(x, -baseline);
            text.fontSize = size;
            text.text = value;
        }

        static Sprite LoadSprite(string name) => Resources.Load<Sprite>("Textures/" + name);

        RectTransform AddGroup(string name, RectTransform parent = null)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent ? parent : canvas, false);
            Place(rect, Width / 2, Height / 2, Width, Height);
            return rect;
        }

        static Image AddImage(RectTransform parent, string sprite, float x, float y, float width, float height)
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
        static TMP_Text AddText(RectTransform parent, float x, float baseline, float size, TMP_FontAsset font,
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
