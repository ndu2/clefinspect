using ndu.ClefInspect.Model;

namespace ndu.ClefInspect.Tests.Model
{
    [TestClass]
    public class TimeZoneDetectorTests
    {
        [TestMethod]
        public void TestNull1()
        {
            TimeZoneDetector tz = new();
            string dt = @"blabla 2024-07-26 12:42:37 blaba";
            int? off = tz.DetermineTzMinutes(null, dt)?.TzMinutes;
            Assert.IsNull(off);
        }
        [TestMethod]
        public void TestNull2()
        {
            TimeZoneDetector tz = new();
            int? off = tz.DetermineTzMinutes(new DateTime(2024, 7, 26, 10, 42, 36), null)?.TzMinutes;
            Assert.IsNull(off);
        }
        [TestMethod]
        public void TestYMD()
        {
            TimeZoneDetector tz = new();
            string dt = @"blabla 2024-07-26 12:42:37 blaba";
            int? off=  tz.DetermineTzMinutes(new DateTime(2024, 7, 26, 10, 42, 36), dt)?.TzMinutes;
            Assert.IsNotNull(off);
            Assert.AreEqual(2 * 60, off.Value);
        }
        [TestMethod]
        public void TestYMD2()
        {
            TimeZoneDetector tz = new();
            string dt = @"blabla 2024-07-26 12:42:37 blaba";
            int? off = tz.DetermineTzMinutes(new DateTime(2024, 7, 26, 12, 42, 37), dt)?.TzMinutes;
            Assert.IsNotNull(off);
            Assert.AreEqual(0, off.Value);
        }
        [TestMethod]
        public void TestDMY()
        {
            TimeZoneDetector tz = new();
            string dt = @"blabla 26.7.2024 12:42:59 blaba";
            int? off = tz.DetermineTzMinutes(new DateTime(2024, 7, 26, 15, 12, 01), dt)?.TzMinutes;
            Assert.IsNotNull(off);
            Assert.AreEqual(-2 * 60 - 30, off.Value);
        }
        [TestMethod]
        public void TestDMY2()
        {
            TimeZoneDetector tz = new();
            string dt = @"blabla 26.7.24 12:42:59 blaba";
            int? off = tz.DetermineTzMinutes(new DateTime(2024, 7, 26, 15, 12, 01), dt)?.TzMinutes;
            Assert.IsNotNull(off);
            Assert.AreEqual(-2 * 60 - 30, off.Value);
        }
        [TestMethod]
        public void TestDMY_TwoDigitYear99()
        {
            TimeZoneDetector tz = new();
            string dt = @"blabla 26.7.99 12:42:59 blaba";
            int? off = tz.DetermineTzMinutes(new DateTime(2099, 7, 26, 10, 42, 01), dt)?.TzMinutes;
            Assert.IsNotNull(off);
            Assert.AreEqual(2 * 60, off.Value);
        }
        [TestMethod]
        public void TestMDY()
        {
            TimeZoneDetector tz = new();
            string dt = @"blabla 7/26/2024 1:42:59 PM blaba";
            int? off = tz.DetermineTzMinutes(new DateTime(2024, 7, 26, 17, 12, 01), dt)?.TzMinutes;
            Assert.IsNotNull(off);
            Assert.AreEqual(-3 * 60 - 30, off.Value);
        }
        [TestMethod]
        public void TestMDY2()
        {
            TimeZoneDetector tz = new();
            string dt = @"blabla 7/26/2024 12:42:59 AM blaba";
            int? off = tz.DetermineTzMinutes(new DateTime(2024, 7, 26, 12, 42, 01), dt)?.TzMinutes;
            Assert.IsNotNull(off);
            Assert.AreEqual(-12 * 60, off.Value);
        }
        [TestMethod]
        public void TestMDY3()
        {
            TimeZoneDetector tz = new();
            string dt = @"blabla 7/26/2024 12:42:59 PM blaba";
            int? off = tz.DetermineTzMinutes(new DateTime(2024, 7, 26, 15, 12, 01), dt)?.TzMinutes;
            Assert.IsNotNull(off);
            Assert.AreEqual(-2 * 60 - 30, off.Value);
        }
        [TestMethod]
        public void TestMDY4()
        {
            TimeZoneDetector tz = new();
            string dt = @"blabla 7/26/2024 12:42 PM blaba";
            int? off = tz.DetermineTzMinutes(new DateTime(2024, 7, 26, 15, 12, 01), dt)?.TzMinutes;
            Assert.IsNotNull(off);
            Assert.AreEqual(-2 * 60 - 30, off.Value);
        }
        [TestMethod]
        public void TestOlderDateInMessageIgnored()
        {
            TimeZoneDetector tz = new();
            string dt = @"build 2023-01-05 10:00";
            int? off = tz.DetermineTzMinutes(new DateTime(2024, 7, 26, 10, 0, 0), dt)?.TzMinutes;
            Assert.IsNull(off);
        }
        [TestMethod]
        public void TestSwappedDayMonthFallsBackToMDY()
        {
            // US date 3 July; read as dmy it is 7 March (4 months earlier) and must be rejected
            TimeZoneDetector tz = new();
            string dt = @"blabla 07/03/2024 10:00 blaba";
            int? off = tz.DetermineTzMinutes(new DateTime(2024, 7, 3, 8, 0, 30), dt)?.TzMinutes;
            Assert.IsNotNull(off);
            Assert.AreEqual(2 * 60, off.Value);
        }
        [TestMethod]
        public void TestNonExistingOffsetIgnored()
        {
            // -02:15 is not a valid time zone offset
            TimeZoneDetector tz = new();
            string dt = @"blabla 2024-07-26 12:42:59 blaba";
            int? off = tz.DetermineTzMinutes(new DateTime(2024, 7, 26, 14, 57, 01), dt)?.TzMinutes;
            Assert.IsNull(off);
        }
    }
}
