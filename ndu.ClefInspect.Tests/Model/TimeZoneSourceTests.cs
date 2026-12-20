using ndu.ClefInspect.Model;
using System;
using System.Collections.Generic;
using System.Text;

namespace ndu.ClefInspect.Tests.Model
{
    [TestClass]
    public class TimeZoneSourceTests
    {
        [TestMethod]
        public void TestFormat0()
        {
            Assert.AreEqual("UTC+00:00", TimeZoneSource.Format(0));
        }
        [TestMethod]
        public void TestFormat_1()
        {
            Assert.AreEqual("UTC+01:00", TimeZoneSource.Format(60));
        }
        [TestMethod]
        public void TestFormat_neg330()
        {
            Assert.AreEqual("UTC-03:30", TimeZoneSource.Format(-3 * 60 - 30));
        }
        [TestMethod]
        public void TestFormat_1230()
        {
            Assert.AreEqual("UTC+12:30", TimeZoneSource.Format(12 * 60 + 30));
        }
    }
}
