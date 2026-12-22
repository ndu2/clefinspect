using ndu.ClefInspect.Model;
using System.Collections.ObjectModel;
using System.Diagnostics;

namespace ndu.ClefInspect.Tests.Model
{
    [TestClass]
    public class ClefTests
    {
        private string _dir = "";

        [TestInitialize]
        public void Init()
        {
            _dir = Path.Combine(Path.GetTempPath(), "ClefTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
        }

        [TestCleanup]
        public void Cleanup()
        {
            Directory.Delete(_dir, true);
        }

        private static string Ev(string msg) => "{\"@t\":\"2024-07-26T10:00:00Z\",\"@m\":\"" + msg + "\"}";

        private string Write(string name, string content)
        {
            string path = Path.Combine(_dir, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            System.IO.File.WriteAllText(path, content);
            return path;
        }

        private static Clef Open(params string[] paths) =>
            new([.. paths.Select(p => new FileInfo(p))], new ReadOnlyCollection<PinPreset>([]));

        private static void WaitFor(Func<bool> condition, string what)
        {
            Stopwatch sw = Stopwatch.StartNew();
            while (!condition())
            {
                if (sw.ElapsedMilliseconds > 10000)
                {
                    Assert.Fail("timeout waiting for " + what);
                }
                Thread.Sleep(20);
            }
        }

        private static List<(int FileId, int Line, string? Msg)> Lines(Clef clef) =>
            [.. clef.ViewFrom(0).Select(l => (l.FileId, l.LineNumber, l.Message))];

        private sealed class CountingUiDispatcher : ndu.ClefInspect.Services.IUiDispatcher
        {
            public int Calls;
            public void Invoke(Action action) { Interlocked.Increment(ref Calls); action(); }
            public void BeginInvoke(Action action) { Interlocked.Increment(ref Calls); action(); }
        }

        [TestMethod]
        public void Dispose_StopsScanningAndUiCalls()
        {
            string path = Write("a.clef", Ev("1") + "\n");
            Clef clef = Open(path);
            WaitFor(() => clef.Count == 1, "first scan");
            clef.Dispose();

            ndu.ClefInspect.Services.IUiDispatcher previous = ndu.ClefInspect.Services.UiDispatcher.Instance;
            CountingUiDispatcher counting = new();
            ndu.ClefInspect.Services.UiDispatcher.Instance = counting;
            try
            {
                System.IO.File.AppendAllText(path, Ev("2") + "\n");
                Thread.Sleep(1500); // three refresh intervals
                Assert.AreEqual(0, counting.Calls);
            }
            finally
            {
                ndu.ClefInspect.Services.UiDispatcher.Instance = previous;
            }
        }

        /// <summary>
        /// blocks the first call until released, like a busy UI thread
        /// </summary>
        private sealed class BlockingUiDispatcher : ndu.ClefInspect.Services.IUiDispatcher
        {
            public int Calls;
            public readonly ManualResetEventSlim Entered = new();
            public readonly ManualResetEventSlim Release = new();
            public void Invoke(Action action) => Call(action);
            public void BeginInvoke(Action action) => Call(action);
            private void Call(Action action)
            {
                if (Interlocked.Increment(ref Calls) == 1)
                {
                    Entered.Set();
                    Release.Wait();
                }
                action();
            }
        }

        [TestMethod]
        public void AutoUpdateToggledDuringScan_DoesNotStartSecondScan()
        {
            string path = Write("a.clef", Ev("1") + "\n");
            ndu.ClefInspect.Services.IUiDispatcher previous = ndu.ClefInspect.Services.UiDispatcher.Instance;
            BlockingUiDispatcher blocking = new();
            ndu.ClefInspect.Services.UiDispatcher.Instance = blocking;
            try
            {
                using Clef clef = Open(path);
                // the first scan blocks in its UI update, still in the loop over the files
                Assert.IsTrue(blocking.Entered.Wait(10000), "scan did not reach the UI update");

                // toggling tailing rearms the timer (500 ms) while the first scan still runs
                clef.AutoUpdate = false;
                clef.AutoUpdate = true;
                Thread.Sleep(1000);
                Assert.AreEqual(1, blocking.Calls, "a second scan ran while the first was still running");

                blocking.Release.Set();
                Thread.Sleep(1000); // first scan ends, then one refresh interval
                CollectionAssert.AreEqual(new[] { (0, 1, "1") }, Lines(clef).ToArray());
            }
            finally
            {
                blocking.Release.Set();
                ndu.ClefInspect.Services.UiDispatcher.Instance = previous;
            }
        }

        [TestMethod]
        public void LineNumbers_ContinueWhileTailing()
        {
            string path = Write("a.clef", Ev("1") + "\n" + Ev("2") + "\n");
            using Clef clef = Open(path);
            WaitFor(() => clef.Count == 2, "first scan");

            System.IO.File.AppendAllText(path, Ev("3") + "\n" + Ev("4") + "\n");
            WaitFor(() => clef.Count == 4, "tailed lines");

            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, Lines(clef).Select(l => l.Line).ToArray());
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 0 }, Lines(clef).Select(l => l.FileId).ToArray());
        }

        [TestMethod]
        public void LineNumbers_CompletedPartialLineKeepsItsNumber()
        {
            string path = Write("a.clef", Ev("1") + "\n" + "{\"@t\":\"2024-07-26T10:00:00Z\",");
            using Clef clef = Open(path);
            WaitFor(() => clef.Count == 2, "first scan");
            Assert.AreEqual(2, Lines(clef)[1].Line);

            System.IO.File.AppendAllText(path, "\"@m\":\"2\"}\n");
            WaitFor(() => Lines(clef)[1].Msg == "2", "completed line");
            System.IO.File.AppendAllText(path, Ev("3") + "\n");
            WaitFor(() => clef.Count == 3, "next line");

            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, Lines(clef).Select(l => l.Line).ToArray());
        }

        [TestMethod]
        public void FileId_AndLineNumbers_PerFile_AlsoWhileTailing()
        {
            string a = Write("a.clef", Ev("a1") + "\n" + Ev("a2") + "\n");
            string b = Write("b.clef", Ev("b1") + "\n");
            using Clef clef = Open(a, b);
            WaitFor(() => clef.Count == 3, "first scan");

            System.IO.File.AppendAllText(b, Ev("b2") + "\n");
            WaitFor(() => clef.Count == 4, "tailed line");

            CollectionAssert.AreEqual(new[] { (0, 1), (0, 2), (1, 1), (1, 2) },
                Lines(clef).Select(l => (l.FileId, l.Line)).ToArray());
        }

        [TestMethod]
        public void LineNumbers_CountSkippedOverLongLine()
        {
            string longLine = Ev(new string('x', 11 * 1024 * 1024));
            string path = Write("a.clef", Ev("1") + "\n" + longLine + "\n" + Ev("3") + "\n");
            using Clef clef = Open(path);
            WaitFor(() => clef.Count == 2, "first scan");
            System.IO.File.AppendAllText(path, Ev("4") + "\n");
            WaitFor(() => clef.Count == 3, "tailed line");

            CollectionAssert.AreEqual(new[] { (1, "1"), (3, "3"), (4, "4") },
                Lines(clef).Select(l => (l.Line, l.Msg)).ToArray());
        }

        [TestMethod]
        public void Tailing_ContinuesAfterOverLongLastLine()
        {
            string longLine = Ev(new string('x', 11 * 1024 * 1024));
            // the over-long last line is still being written: no newline yet
            string path = Write("a.clef", Ev("1") + "\n" + longLine[..(longLine.Length - 10)]);
            using Clef clef = Open(path);
            WaitFor(() => clef.Count >= 1 && clef.SeekPos == new FileInfo(path).Length, "first scan");

            System.IO.File.AppendAllText(path, longLine[(longLine.Length - 10)..] + "\n" + Ev("3") + "\n");
            WaitFor(() => Lines(clef).Any(l => l.Msg == "3"), "line after the over-long line");
            System.IO.File.AppendAllText(path, Ev("4") + "\n");
            WaitFor(() => Lines(clef).Any(l => l.Msg == "4"), "next tailed line");

            CollectionAssert.AreEqual(new[] { (1, "1"), (3, "3"), (4, "4") },
                Lines(clef).Select(l => (l.Line, l.Msg)).ToArray());
        }

        [TestMethod]
        public void LineNumbers_OverLongLineWithNulByte()
        {
            string longLine = Ev(new string('x', 10 * 1024 * 1024) + "\0" + new string('x', 1024 * 1024));
            string path = Write("a.clef", Ev("1") + "\n" + longLine + "\n" + Ev("3") + "\n");
            using Clef clef = Open(path);
            WaitFor(() => Lines(clef).Any(l => l.Msg == "3"), "line after the over-long line");

            CollectionAssert.AreEqual(new[] { (1, "1"), (3, "3") },
                Lines(clef).Select(l => (l.Line, l.Msg)).ToArray());
        }
    }
}
