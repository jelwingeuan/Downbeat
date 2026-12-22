using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using NUnit.Framework;

namespace Downbeat.Tests
{
    public class PressLogTests
    {
        [Test]
        public void FormatRow_UsesInvariantCultureAndSignedErrorInMs()
        {
            CultureInfo previous = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
            try
            {
                string row = PressLog.FormatRow("tap_test", 3, "hit", 12.5, 12.51, 100.25, 2.98, 0.6);
                Assert.AreEqual("tap_test,3,hit,12.500000,12.510000,100.250000,2.980000,5,-20.000", row);
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
        }

        [Test]
        public void FormatRow_WithoutSongTime_LeavesSongColumnsEmpty()
        {
            string row = PressLog.FormatRow("press_to_sound", 0, "hit", 1, 1.01, 2, double.NaN, double.NaN);
            Assert.AreEqual("press_to_sound,0,hit,1.000000,1.010000,2.000000,,,", row);
            Assert.AreEqual(PressLog.Columns.Split(',').Length, row.Split(',').Length);
        }

        [Test]
        public void WriteInfo_UsesInvariantCulture_AndLeavesNaNEmpty()
        {
            CultureInfo previous = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
            string path = null;
            try
            {
                using (var log = new PressLog(Path.GetTempPath(), DateTime.Now, new KeyValuePair<string, string>[0]))
                {
                    path = log.FilePath;
                    log.WriteInfo("status", "complete");
                    log.WriteInfo("late_frames", 12, "0");
                    log.WriteInfo("median_ms", 83.4567, "F3");
                    log.WriteInfo("sd_ms", double.NaN, "F3");
                }

                CollectionAssert.AreEqual(
                    new[] { PressLog.Columns, "# status=complete", "# late_frames=12", "# median_ms=83.457", "# sd_ms=" },
                    File.ReadAllLines(path));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
                if (path != null) File.Delete(path);
            }
        }

        [Test]
        public void WritesHeaderThenFlushedRows_AndNeverOverwrites()
        {
            string dir = Path.Combine(Path.GetTempPath(), "downbeat_presslog_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var now = new DateTime(2026, 12, 21, 9, 5, 7);
                var info = new[] { new KeyValuePair<string, string>("output_mode", "wired") };
                using (var first = new PressLog(dir, now, info))
                using (var second = new PressLog(dir, now, info))
                {
                    first.Write("tap_test", 0, "hit", 1, 1, 1, 0.6, 0.6);
                    Assert.AreEqual(Path.Combine(dir, "timing_20261221_090507.csv"), first.FilePath);
                    Assert.AreEqual(Path.Combine(dir, "timing_20261221_090507_2.csv"), second.FilePath);

                    string[] lines;
                    using (var stream = new FileStream(first.FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    using (var reader = new StreamReader(stream))
                        lines = reader.ReadToEnd().TrimEnd().Split('\n');

                    Assert.AreEqual(3, lines.Length);
                    Assert.AreEqual("# output_mode=wired", lines[0].TrimEnd('\r'));
                    Assert.AreEqual(PressLog.Columns, lines[1].TrimEnd('\r'));
                    Assert.AreEqual("tap_test,0,hit,1.000000,1.000000,1.000000,0.600000,1,0.000", lines[2].TrimEnd('\r'));
                }
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }
    }
}
