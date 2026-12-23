using System;
using UnityEngine;

namespace Downbeat
{
    /// <summary>Song time from the audio clock, plus a sample-accurate metronome.</summary>
    [DefaultExecutionOrder(-100)] // so other scripts read this frame's SongTime
    public sealed class RhythmClock : MonoBehaviour
    {
        // Also the longest stall that loses no click. 1 s of eighths at 200 per minute uses 5 of the 8 sources.
        const double LookAheadSeconds = 1.0;
        const int PoolSize = 8;
        const float ClickSeconds = 0.03f;

        /// <summary>
        /// Step and its dsp time. Raised when the click is scheduled, up to 1 s BEFORE it sounds.
        /// Not raised for skipped clicks.
        /// </summary>
        public event Action<int, double> ClickScheduled;

        public bool IsRunning { get; private set; }
        public MeterPattern Pattern { get; private set; }
        public double StartDspTime { get; private set; }

        /// <summary>Clicks never played since StartPattern, because a stall made them late.</summary>
        public int SkippedClicks { get; private set; }

        /// <summary>Seconds since step 0, updated once per frame. Negative during the lead-in.</summary>
        public double SongTime => smoothedDspTime - StartDspTime;

        readonly AudioSource[] sources = new AudioSource[PoolSize];
        readonly double[] freeAt = new double[PoolSize]; // dsp time at which each source's click ends
        AudioClip accentClip;
        AudioClip normalClip;
        DspSmoother smoother = new DspSmoother();
        double smoothedDspTime;
        double lateMargin;
        int nextSource;
        int nextStep;
        int clickCount;

        void Awake()
        {
            accentClip = CreateClick("Accent click", 1500f);
            normalClip = CreateClick("Normal click", 1000f);
            for (int i = 0; i < PoolSize; i++)
            {
                sources[i] = gameObject.AddComponent<AudioSource>();
                sources[i].playOnAwake = false;
                sources[i].spatialBlend = 0f;
            }

            // dspTime can be one buffer old, and the next buffer may be mixed while we schedule.
            // A click closer than that could start late.
            AudioSettings.GetDSPBufferSize(out int bufferLength, out _);
            lateMargin = 2.0 * bufferLength / AudioSettings.outputSampleRate;
        }

        /// <summary>
        /// Restarts from step 0 after the lead-in. SongTime runs on after the last of the clicks.
        /// Call from Start or later, not Awake.
        /// </summary>
        public void StartPattern(MeterPattern pattern, int clicks = int.MaxValue, double leadSeconds = 1.0)
        {
            Stop();
            double dspTime = AudioSettings.dspTime;
            smoother = new DspSmoother();
            smoothedDspTime = smoother.Update(Time.realtimeSinceStartupAsDouble, dspTime);
            Pattern = pattern;
            StartDspTime = dspTime + leadSeconds;
            nextStep = 0;
            clickCount = clicks;
            SkippedClicks = 0;
            IsRunning = true;
        }

        /// <summary>Cancels scheduled clicks. SongTime keeps its last value.</summary>
        public void Stop()
        {
            IsRunning = false;
            for (int i = 0; i < PoolSize; i++)
            {
                sources[i].Stop();
                freeAt[i] = 0;
            }
        }

        /// <summary>Song time at a recent realtimeSinceStartup, such as an input event's timestamp.</summary>
        public double SongTimeAt(double realtime) => smoother.DspTimeAt(realtime) - StartDspTime;

        void Update()
        {
            if (!IsRunning) return;

            double dspTime = AudioSettings.dspTime;
            smoothedDspTime = smoother.Update(Time.realtimeSinceStartupAsDouble, dspTime);
            ScheduleClicks(dspTime);
        }

        void ScheduleClicks(double dspTime)
        {
            int skipped = 0;
            // IsRunning is checked each time because a ClickScheduled handler may call Stop.
            while (IsRunning && nextStep < clickCount)
            {
                double clickTime = StartDspTime + Pattern.StepTime(nextStep);
                if (clickTime > dspTime + LookAheadSeconds) break;

                if (clickTime < dspTime + lateMargin)
                {
                    skipped++;
                    SkippedClicks++;
                    nextStep++;
                    continue;
                }

                // Round robin, so if this source is busy they all are. Try again next frame.
                if (freeAt[nextSource] > dspTime) break;

                AudioSource source = sources[nextSource];
                source.clip = Pattern.IsAccent(nextStep) ? accentClip : normalClip;
                source.PlayScheduled(clickTime);
                freeAt[nextSource] = clickTime + ClickSeconds;
                nextSource = (nextSource + 1) % PoolSize;

                int step = nextStep++; // advance first, in case a handler calls StartPattern
                ClickScheduled?.Invoke(step, clickTime);
            }

            if (skipped > 0)
                Debug.LogWarning($"RhythmClock: skipped {skipped} late click(s) before step {nextStep}.", this);
        }

        internal static AudioClip CreateClick(string clipName, float frequency)
        {
            int sampleRate = AudioSettings.outputSampleRate;
            var samples = new float[Mathf.RoundToInt(ClickSeconds * sampleRate)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / sampleRate;
                // Cosine, not sine, so the very first sample is at full amplitude.
                samples[i] = Mathf.Cos(2f * Mathf.PI * frequency * t) * Mathf.Exp(-t / 0.005f);
            }

            AudioClip clip = AudioClip.Create(clipName, samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
