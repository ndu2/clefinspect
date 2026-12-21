using ndu.ClefInspect.Model;
using ndu.ClefInspect.ViewModel;

namespace ndu.ClefInspect.Tests.Model
{
    [TestClass]
    public class DateParseTests
    {
        // event timestamps are local DateTimes, as ClefLine parses "@t"
        private static readonly DateTime Evt = new DateTime(2024, 7, 26, 10, 42, 37, DateTimeKind.Utc).ToLocalTime();
        private static readonly TimeZoneSource Tz = new(2 * 60);

        [TestMethod]
        public void RoundTrip_Utc()
        {
            string s = MainViewSettings.Format(Evt, false, null)!;
            Assert.AreEqual(Evt, MainViewSettings.Parse(s, false, null));
        }
        [TestMethod]
        public void RoundTrip_SourceTimeZone()
        {
            string s = MainViewSettings.Format(Evt, true, Tz)!;
            Assert.AreEqual("2024-07-26 12:42:37+02:00", s);
            Assert.AreEqual(Evt, MainViewSettings.Parse(s, true, Tz));
        }
        [TestMethod]
        public void RoundTrip_LocalSystemTime()
        {
            string s = MainViewSettings.Format(Evt, true, null)!;
            Assert.AreEqual(Evt, MainViewSettings.Parse(s, true, null));
        }
        [TestMethod]
        public void NoOffset_InterpretedInSourceTimeZone()
        {
            DateTime dt = MainViewSettings.Parse("2024-07-26 12:42:37", true, Tz);
            Assert.AreEqual(DateTimeKind.Local, dt.Kind);
            Assert.AreEqual(Evt, dt);
        }
        [TestMethod]
        public void NoOffset_InterpretedAsUtc()
        {
            DateTime dt = MainViewSettings.Parse("2024-07-26 10:42:37", false, null);
            Assert.AreEqual(DateTimeKind.Local, dt.Kind);
            Assert.AreEqual(Evt, dt);
        }
        [TestMethod]
        public void NoOffset_InterpretedAsLocalSystemTime()
        {
            DateTime dt = MainViewSettings.Parse("2024-07-26 12:42:37", true, null);
            Assert.AreEqual(new DateTime(2024, 7, 26, 12, 42, 37, DateTimeKind.Local), dt);
        }
        [TestMethod]
        public void ExplicitOffset_Honored()
        {
            // explicit offset wins over the displayed time zone
            DateTime dt = MainViewSettings.Parse("2024-07-26 05:42:37-05:00", true, Tz);
            Assert.AreEqual(Evt, dt);
            dt = MainViewSettings.Parse("2024-07-26 10:42:37Z", true, Tz);
            Assert.AreEqual(Evt, dt);
        }
    }
}
