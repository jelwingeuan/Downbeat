using UnityEngine;

namespace Downbeat
{
    /// <summary>Counts the frames of one run, and the late ones among them.</summary>
    public sealed class FrameCounter
    {
        readonly int startFrame = Time.frameCount;
        readonly double refreshHz;

        public int Frames { get; private set; }
        public int Late { get; private set; }

        public FrameCounter()
        {
            float xrHz = PressLog.XrRefreshRate();
            refreshHz = xrHz > 0 ? xrHz : Screen.currentResolution.refreshRateRatio.value;
        }

        /// <summary>Call once per frame.</summary>
        public void Count()
        {
            if (Time.frameCount <= startFrame + 1) return; // these include the time spent starting the run
            Frames++;
            if (TestResult.IsLateFrame(Time.unscaledDeltaTime, refreshHz)) Late++;
        }
    }
}
