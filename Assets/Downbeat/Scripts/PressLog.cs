using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.XR;

namespace Downbeat
{
    /// <summary>
    /// One CSV file per test run, flushed after every row. Lines before and after the rows start with "#".
    /// </summary>
    public sealed class PressLog : IDisposable
    {
        public const string Columns =
            "test,index,button,event_realtime,frame_realtime,dsp_at_frame,song_time_at_event,nearest_step,error_ms";

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        readonly StreamWriter writer;

        public string FilePath { get; }

        public PressLog(string directory, DateTime now, IEnumerable<KeyValuePair<string, string>> info)
        {
            string stem = "timing_" + now.ToString("yyyyMMdd_HHmmss", Inv);
            FilePath = Path.Combine(directory, stem + ".csv");
            for (int n = 2; File.Exists(FilePath); n++) // two runs in the same second
                FilePath = Path.Combine(directory, $"{stem}_{n}.csv");

            writer = new StreamWriter(new FileStream(FilePath, FileMode.CreateNew, FileAccess.Write, FileShare.Read))
            {
                AutoFlush = true
            };
            foreach (var pair in info) WriteInfo(pair.Key, pair.Value);
            writer.WriteLine(Columns);
        }

        /// <summary>Opens a log in persistentDataPath with this device's audio and display settings.</summary>
        public static PressLog Open(string outputMode)
        {
            AudioSettings.GetDSPBufferSize(out int bufferLength, out int numBuffers);
            float xrHz = XrRefreshRate();
            return new PressLog(Application.persistentDataPath, DateTime.Now, new[]
            {
                Pair("device_model", SystemInfo.deviceModel),
                Pair("output_sample_rate", AudioSettings.outputSampleRate.ToString(Inv)),
                Pair("dsp_buffer_length", bufferLength.ToString(Inv)),
                Pair("dsp_num_buffers", numBuffers.ToString(Inv)),
                Pair("target_frame_rate", Application.targetFrameRate.ToString(Inv)),
                Pair("xr_refresh_rate", xrHz > 0 ? xrHz.ToString(Inv) : ""),
                Pair("output_mode", outputMode),
                Pair("app_version", Application.version),
            });
        }

        public void WriteInfo(string key, string value) => writer.WriteLine($"# {key}={value}");

        /// <summary>NaN leaves the value empty.</summary>
        public void WriteInfo(string key, double value, string format) => WriteInfo(key, Num(value, format));

        public void Write(string test, int index, string button, double eventRealtime, double frameRealtime,
            double dspAtFrame, double songTime, double unit) =>
            writer.WriteLine(FormatRow(test, index, button, eventRealtime, frameRealtime, dspAtFrame, songTime, unit));

        /// <summary>songTime or unit NaN leaves the song columns empty. error_ms is negative when early.</summary>
        public static string FormatRow(string test, int index, string button, double eventRealtime,
            double frameRealtime, double dspAtFrame, double songTime, double unit)
        {
            bool hasSong = !double.IsNaN(songTime) && !double.IsNaN(unit);
            string nearest = hasSong ? TimingStats.NearestStep(songTime, unit).ToString(Inv) : "";
            string error = hasSong ? Num(TimingStats.SignedError(songTime, unit) * 1000, "F3") : "";
            return string.Join(",", test, index.ToString(Inv), button, Num(eventRealtime, "F6"),
                Num(frameRealtime, "F6"), Num(dspAtFrame, "F6"), hasSong ? Num(songTime, "F6") : "", nearest, error);
        }

        public void Dispose() => writer.Dispose();

        static string Num(double value, string format) => double.IsNaN(value) ? "" : value.ToString(format, Inv);

        static KeyValuePair<string, string> Pair(string key, string value) =>
            new KeyValuePair<string, string>(key, value);

        /// <summary>The headset display's reported rate in Hz, or 0 without one.</summary>
        public static float XrRefreshRate()
        {
            var displays = new List<XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(displays);
            foreach (var display in displays)
                if (display.running && display.TryGetDisplayRefreshRate(out float hz))
                    return hz;
            return 0;
        }
    }
}
