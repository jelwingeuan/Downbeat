using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Downbeat.TimingTestView;

namespace Downbeat
{
    /// <summary>
    /// One spot where beats come out: a faint outline until a numbered core appears and the ring closes onto it,
    /// landing exactly on the beat. Bursts in the colour of the player's result.
    /// </summary>
    public sealed class BeatRing
    {
        /// <summary>Beats between the ring coming out and its beat.</summary>
        public const int LeadBeats = 2;

        const float CoreSize = 0.4f; // of the ring's radius when it comes out
        const float PulseBeats = 0.3f; // 0.15 s at 120 bpm
        const float BurstSeconds = 0.3f;
        const int Rays = 12, Spokes = 6;

        readonly CanvasGroup beat, burst;
        readonly Image ring, core;
        readonly TMP_Text number;
        readonly Image[] burstParts = new Image[Rays + Spokes + 1];
        int shownNumber;
        float burstAt = float.NegativeInfinity;

        public BeatRing(RectTransform parent, float x, float y, float z, float radius)
        {
            RectTransform spot = AddGroup(parent, "Beat ring", x, y);
            spot.anchoredPosition3D += Vector3.forward * z;
            AddCircle(spot, radius, RingColor(Dim, 0.22f));

            burst = AddGroup(spot, "Burst", 0, 0).gameObject.AddComponent<CanvasGroup>();
            var burstRect = (RectTransform)burst.transform;
            burstParts[0] = AddCircle(burstRect, radius, White);
            for (int i = 0; i < Rays; i++) burstParts[1 + i] = AddLine((i + 0.5f) / Rays, 1.1f, 1.32f, 0.055f);
            for (int i = 0; i < Spokes; i++) burstParts[1 + Rays + i] = AddLine((float)i / Spokes, 0.55f, 0.92f, 0.03f);

            // Points out from the middle. from, to and width are in radii.
            Image AddLine(float turns, float from, float to, float width)
            {
                float angle = 2 * Mathf.PI * turns, at = radius * (from + to) / 2;
                Image line = AddImage(burstRect, null, at * Mathf.Sin(angle), -at * Mathf.Cos(angle),
                    radius * width, radius * (to - from));
                line.rectTransform.localRotation = Quaternion.Euler(0, 0, -360 * turns);
                return line;
            }

            beat = AddGroup(spot, "Beat", 0, 0).gameObject.AddComponent<CanvasGroup>();
            var beatRect = (RectTransform)beat.transform;
            ring = AddCircle(beatRect, radius, White);
            float coreSize = radius * CoreSize * 2 * 512 / 455; // the band's outer radius is 455 of 512 px
            core = AddImage(beatRect, "WheelBand", 0, 0, coreSize, coreSize);
            float textSize = radius * 0.42f;
            number = AddText(beatRect, 0, textSize * 0.35f, textSize, Bold, White, 0.5f);

            Clear();
            Animate();
        }

        /// <summary>Back to the faint outline. A burst still runs out.</summary>
        public void Clear() => beat.alpha = 0;

        /// <param name="phase">Beats since its beat: -2 when it comes out, 0 when the ring lands, 1 when it is gone.</param>
        public void Draw(int beatInBar, float phase, bool accent)
        {
            if (beatInBar != shownNumber)
            {
                shownNumber = beatInBar;
                number.text = beatInBar.ToString();
            }

            Color color = accent ? Amber : Violet;
            float lit = phase < 0 ? 0 : Mathf.Clamp01(1 - phase / PulseBeats);
            ring.color = color;
            ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(1, CoreSize, 1 + phase / LeadBeats);
            core.color = RingColor(color, Mathf.Lerp(0.3f, 1, lit));
            core.rectTransform.localScale = Vector3.one * (1 + 0.25f * lit);
            // Stays until a miss would show, half a beat after.
            beat.alpha = Mathf.Clamp01(Mathf.Min((phase + LeadBeats) * 4, 2 - 2 * phase));
        }

        public void Burst(Color color)
        {
            foreach (Image part in burstParts) part.color = color;
            burstAt = Time.realtimeSinceStartup;
        }

        /// <summary>Call every frame while shown.</summary>
        public void Animate()
        {
            float age = Mathf.Clamp01((Time.realtimeSinceStartup - burstAt) / BurstSeconds);
            burst.alpha = 1 - age * age;
            burst.transform.localScale = Vector3.one * Mathf.Lerp(0.9f, 1.1f, age);
        }

        static Image AddCircle(RectTransform parent, float radius, Color color)
        {
            float size = radius * 2 * 512 / 480; // the circle's radius is 480 of the texture's 512 px
            Image circle = AddImage(parent, "GroupArc", 0, 0, size, size);
            circle.color = color;
            return circle;
        }

        static Color RingColor(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
    }
}
