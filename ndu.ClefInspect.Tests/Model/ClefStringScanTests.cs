using System.Collections.ObjectModel;
using System.Diagnostics;
using ndu.ClefInspect.Model;
using static ndu.ClefInspect.Model.Configuration;

namespace ndu.ClefInspect.Tests.Model
{
    /// <summary>
    /// Exercises CLEF scanning (byte/line parsing, JSON indexing, message rendering, pin-preset
    /// matching. the latter for now, might refactor at some point out of Clef)
    /// </summary>
    [TestClass]
    public class ClefStringScanTests
    {
        private const string Sample =
            "{\"@t\":\"2026-06-30T10:00:00Z\",\"@l\":\"Information\",\"@mt\":\"User {u} logged in\",\"u\":5}\n" +
            "{\"@t\":\"2026-06-30T10:00:01Z\",\"@l\":\"Error\",\"@m\":\"boom happened\",\"@x\":\"System.Exception: x\",\"@i\":\"abc\"}\n" +
            "{\"@t\":\"2026-06-30T10:00:02Z\",\"@m\":\"plain line\"}\n";

        private static IList<ClefLine> Scan(string text, params PinPreset[] presets)
        {
            ClefString clef = new(text, new ReadOnlyCollection<PinPreset>(presets));
            // ClefString scans on a background task; wait for all lines to land.
            int expected = text.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length;
            Stopwatch sw = Stopwatch.StartNew();
            while (clef.Count < expected && sw.ElapsedMilliseconds < 3000)
            {
                Thread.Sleep(10);
            }
            return clef.ViewFrom(0);
        }

        [TestMethod]
        public void Scan_ParsesEveryLine()
        {
            Assert.AreEqual(3, Scan(Sample).Count);
        }

        [TestMethod]
        public void Scan_RendersMessageTemplate()
        {
            IList<ClefLine> lines = Scan(Sample);
            Assert.AreEqual("User 5 logged in", lines[0].Message);
        }

        [TestMethod]
        public void Scan_ReadsLevelExceptionAndEventId()
        {
            IList<ClefLine> lines = Scan(Sample);
            Assert.AreEqual("Information", lines[0].Level);
            Assert.AreEqual("Error", lines[1].Level);
            Assert.AreEqual("abc", lines[1].EventId);
            Assert.IsNotNull(lines[1].Exception);
            // A line without @l falls back to the schema default.
            Assert.AreEqual(ClefSchema.LEVEL_EMPTY, lines[2].Level);
        }

        [TestMethod]
        public void Scan_IndexesLevelProperty()
        {
            ClefString clef = new(Sample, new ReadOnlyCollection<PinPreset>([]));
            Stopwatch sw = Stopwatch.StartNew();
            while (clef.Count < 3 && sw.ElapsedMilliseconds < 3000)
            {
                // wait for the thread in ClefString
                Thread.Sleep(10);
            }
            Assert.IsTrue(clef.Properties.ContainsKey(ClefSchema.LEVEL_KEY));
            var values = clef.Properties[ClefSchema.LEVEL_KEY].Item2;
            Assert.IsTrue(values.ContainsKey("Information"));
            Assert.IsTrue(values.ContainsKey("Error"));
        }

        [TestMethod]
        public void Scan_AutoPinsLinesMatchingAPreset()
        {
            PinPreset preset = new(new PinPresetOptions { Name = "boom", Enabled = true, SearchText = ["boom"] });
            IList<ClefLine> lines = Scan(Sample, preset);

            Assert.IsTrue(lines[1].HasPin(), "the line containing 'boom' should auto-pin");
            Assert.IsFalse(lines[0].HasPin(), "non-matching lines should not auto-pin");
        }
    }
}
