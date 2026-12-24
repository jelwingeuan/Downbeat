using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Downbeat.TimingTestView;

namespace Downbeat
{
    /// <summary>
    /// The tutorial's play screen, in the open around the player: beat rings on both sides, the count-in and grades
    /// in the middle, and a fretboard on the floor with the amp at its far end. Sizes are in mm, right and down from
    /// each canvas's origin.
    /// </summary>
    public sealed class TutorialStage
    {
        const float NeckStart = 0.8f, NeckLength = 3f; // metres from the player
        const float FretGap = 250;
        const float ProgressWidth = 900;
        const float PopSeconds = 0.12f;

        static readonly Color Night = new Color32(0x07, 0x02, 0x0f, 0xff);
        static readonly Color NeckFill = new Color32(0x14, 0x09, 0x24, 0xff);

        // Upper left, upper right, lower right, lower left. The lower ones are smaller and further away.
        static readonly (float x, float y, float z, float radius)[] Spots =
            { (-950, -190, 0, 280), (950, -190, 0, 280), (680, 300, 600, 220), (-680, 300, 600, 220) };

        readonly RectTransform play, neck;
        readonly BeatRing[] rings = new BeatRing[BeatSpots.Count];
        readonly TMP_Text word, note, combo, prompt, bar;
        readonly RectTransform progress;
        readonly CanvasGroup glow;
        readonly PassiveAmp amp;

        HitJudge judge;
        int[] spots;
        Camera head;
        CameraClearFlags oldClearFlags;
        Color oldBackground;

        public TutorialStage(Transform parent)
        {
            play = AddCanvas(parent, "Tutorial Play", 0, 0);
            bar = AddText(play, 0, -440, 54, Medium, Dim, 0.5f);
            AddImage(play, null, 0, -395, ProgressWidth, 14).color = SegmentOff;
            progress = AddImage(play, null, -ProgressWidth / 2, -395, ProgressWidth, 14).rectTransform;
            progress.GetComponent<Image>().color = Violet;
            progress.pivot = new Vector2(0, 0.5f);
            float accentsAt = (float)(Tutorial.FirstAccentBar - 1) / Tutorial.Bars;
            AddImage(play, null, ProgressWidth * (accentsAt - 0.5f), -395, 6, 40).color = White;
            prompt = AddText(play, 0, -285, 64, Bold, White, 0.5f);
            word = AddText(play, 0, -20, 140, Bold, White, 0.5f);
            note = AddText(play, 0, 55, 64, Medium, White, 0.5f);
            combo = AddText(play, 0, 132, 60, Bold, Dim, 0.5f);
            for (int i = 0; i < rings.Length; i++)
                rings[i] = new BeatRing(play, Spots[i].x, Spots[i].y, Spots[i].z, Spots[i].radius);

            neck = AddCanvas(parent, "Tutorial Neck", 0, 0);
            neck.GetComponent<Canvas>().sortingOrder = -1; // behind the rings and the panel
            const float length = NeckLength * 1000;
            AddImage(neck, null, 0, -length / 2, 1000, length).color = NeckFill;
            RectTransform frets = AddGroup(neck, "Frets", 0, 0);
            glow = frets.gameObject.AddComponent<CanvasGroup>();
            for (float at = 0; at <= length; at += FretGap) AddImage(frets, null, 0, -at, 1000, 16).color = Violet;
            foreach (int side in new[] { -1, 1 })
                AddImage(frets, null, side * 500, -length / 2, 16, length).color = Magenta;
            for (int i = 0; i < 4; i++) // the lowest string is the thickest
                AddImage(neck, null, -330 + 220 * i, -length / 2, 18 - 3 * i, length).color = Dim;

            amp = new PassiveAmp(parent);
            play.gameObject.SetActive(false);
            neck.gameObject.SetActive(false);
            amp.Visible = false;
        }

        /// <param name="eyes">The panel's distance is measured from here. The neck is on the floor, y = 0.</param>
        public void MoveTo(Vector3 eyes, Quaternion rotation)
        {
            Vector3 forward = rotation * Vector3.forward;
            play.SetPositionAndRotation(eyes + forward * 2f, rotation);
            Vector3 feet = new Vector3(eyes.x, 0, eyes.z);
            neck.SetPositionAndRotation(feet + forward * NeckStart, rotation * Quaternion.Euler(90, 0, 0));
            amp.MoveTo(feet + forward * (NeckStart + NeckLength + 0.05f), rotation);
        }

        /// <summary>Turns the surroundings dark and shows the neck and the amp.</summary>
        public void Open()
        {
            neck.gameObject.SetActive(true);
            glow.alpha = 0.35f;
            amp.Visible = true;
            amp.Animate(); // at rest, if the player left in the middle of a thump
            head = Camera.main;
            if (!head) return;
            oldClearFlags = head.clearFlags;
            oldBackground = head.backgroundColor;
            head.clearFlags = CameraClearFlags.SolidColor;
            head.backgroundColor = Night;
        }

        public void Close()
        {
            ShowPlay(null, null);
            neck.gameObject.SetActive(false);
            amp.Visible = false;
            if (!head) return;
            head.clearFlags = oldClearFlags;
            head.backgroundColor = oldBackground;
        }

        /// <param name="newJudge">Null hides the play screen.</param>
        public void ShowPlay(HitJudge newJudge, int[] newSpots)
        {
            judge = newJudge;
            spots = newSpots;
            play.gameObject.SetActive(judge != null);
        }

        /// <summary>Everything that only changes with the beat or a result.</summary>
        /// <param name="beat">Negative in the count-in.</param>
        public void ShowTexts(int beat, HitResult? result)
        {
            int current = Mathf.Clamp(beat, 0, judge.Beats - 1);
            int barStart = current - current % BeatSpots.Count;
            bar.text = $"Bar {current / BeatSpots.Count + 1} of {Tutorial.Bars}";

            bool accentComesOut = false;
            for (int ahead = 1; ahead <= BeatRing.LeadBeats; ahead++) accentComesOut |= judge.WantsAccent(beat + ahead);
            prompt.text = judge.WantsAccent(barStart) ? AmberText("A on 1") + ", B on 2 3 4"
                : accentComesOut ? AmberText("Next: A on beat 1") : "B on every beat";

            combo.text = beat < 0 ? "" : $"Combo {judge.Combo}";
            word.color = result != null ? ColorOf(result.Value) : White;
            note.color = result != null && result.Value.WrongButton ? Red : White;
            if (result != null)
            {
                word.text = WordOf(result.Value);
                note.text = NoteOf(result.Value);
            }
            else if (beat >= 0)
            {
                word.text = note.text = "";
            }
            else
            {
                // READY for the lead-in and 2 clicks, then 3, 2, 1 for 2 clicks each.
                word.text = beat < -6 ? "READY" : ((1 - beat) / 2).ToString();
                note.text = beat < -6 ? "Listen" : "";
            }
        }

        public void React(HitResult result)
        {
            rings[spots[result.Beat]].Burst(ColorOf(result));
            if (result.OnBeat) amp.Thump();
        }

        /// <summary>Call every frame.</summary>
        /// <param name="time">In beats from the song's first beat.</param>
        /// <param name="resultAge">Seconds the current result has been shown.</param>
        public void Animate(float time, float resultAge)
        {
            int beat = Mathf.FloorToInt(time);
            for (int i = 0; i < rings.Length; i++)
            {
                // The beat now playing and the ones coming out are all in different spots.
                int b = Mathf.Max(0, beat), end = Mathf.Min(beat + BeatRing.LeadBeats + 1, judge.Beats);
                while (b < end && spots[b] != i) b++;
                if (b < end) rings[i].Draw(b % BeatSpots.Count + 1, time - b, judge.WantsAccent(b));
                else rings[i].Clear();
                rings[i].Animate();
            }
            amp.Animate();

            bool onBeat = beat >= -Tutorial.CountInClicks && beat <= judge.Beats;
            glow.alpha = 0.35f + (onBeat ? 0.45f * Mathf.Clamp01(1 - 2 * (time - beat)) : 0);
            progress.localScale = new Vector3(Mathf.Clamp01(time / judge.Beats), 1, 1);
            word.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.25f, 1, resultAge / PopSeconds);
        }

        static string AmberText(string text) => "<color=#ffa229>" + text + "</color>";
    }
}
