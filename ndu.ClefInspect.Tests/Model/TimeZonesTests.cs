using ndu.ClefInspect.Model;

namespace ndu.ClefInspect.Tests.Model
{
    [TestClass]
    public class TimeZonesTests
    {
        [TestMethod]
        public void Default_IsLocalSystemTime()
        {
            Assert.AreEqual("system", TimeZones.DefaultTimeZoneKey);
            Assert.AreEqual("system", new Configuration.ViewSettingsOptions().SourceTimeZoneConfig);
        }

        [TestMethod]
        public void AllTimeZones_MatchLookup()
        {
            Assert.HasCount(40, TimeZones.AllTimeZones);
            Assert.HasCount(40, TimeZones.UtcOffsetLookup);
            Assert.AreEqual("UTC-12:00", TimeZones.AllTimeZones[0]);
            Assert.AreEqual("UTC+14:00", TimeZones.AllTimeZones[^1]);
            int previous = int.MinValue;
            foreach (string tz in TimeZones.AllTimeZones)
            {
                int minutes = TimeZones.UtcOffsetLookup[tz];
                Assert.IsGreaterThan(previous, minutes);
                Assert.AreEqual(tz, TimeZoneSource.Format(minutes));
                previous = minutes;
            }
            Assert.AreEqual(-9 * 60 - 30, TimeZones.UtcOffsetLookup["UTC-09:30"]);
            Assert.AreEqual(0, TimeZones.UtcOffsetLookup["UTC+00:00"]);
            Assert.AreEqual(5 * 60 + 45, TimeZones.UtcOffsetLookup["UTC+05:45"]);
        }

        [TestMethod]

        public void GetLabel()
        {
            Assert.AreEqual("Local System Time", TimeZones.GetLabel("system"));
            Assert.AreEqual("Time Zone of Logfile", TimeZones.GetLabel("logfile"));
            Assert.AreEqual("UTC-03:30", TimeZones.GetLabel("UTC-03:30"));
        }
    }
}
