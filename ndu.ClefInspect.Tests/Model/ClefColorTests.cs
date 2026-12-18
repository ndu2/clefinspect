using System.ComponentModel;
using ndu.ClefInspect.Model;

namespace ndu.ClefInspect.Tests.Model
{
    [TestClass]
    public class ClefColorTests
    {
        [TestMethod]
        public void Parse6DigitHex_RoundTripsToWpfArgbString()
        {
            // The format in ClefInspect.defaults.json
            ClefColor c = ClefColor.Parse("#4DA84D");
            Assert.AreEqual(0xFF, c.A);
            Assert.AreEqual(0x4D, c.R);
            Assert.AreEqual(0xA8, c.G);
            Assert.AreEqual(0x4D, c.B);
            // ToString must match WPF SolidColorBrush.ToString() so existing configs round-trip.
            Assert.AreEqual("#FF4DA84D", c.ToString());
        }

        [TestMethod]
        public void Parse8DigitArgbHex_IsStable()
        {
            ClefColor c = ClefColor.Parse("#FF4DA84D");
            Assert.AreEqual("#FF4DA84D", c.ToString());
        }

        [TestMethod]
        public void ParseNamedColor_MatchesKnownColor()
        {
            Assert.AreEqual(ClefColor.Yellow, ClefColor.Parse("Yellow"));
            Assert.AreEqual("#FFFFFF00", ClefColor.Parse("Yellow").ToString());
        }

        [TestMethod]
        public void ParseInvalid_FallsBackToGrayText()
        {
            Assert.AreEqual(ClefColor.GrayText, ClefColor.Parse("not-a-color"));
            Assert.AreEqual(ClefColor.GrayText, ClefColor.Parse(null));
        }

        [TestMethod]
        public void TypeConverter_BindsStringToClefColor()
        {
            // This is the path Microsoft.Extensions.Configuration uses to bind a JSON string
            // onto the ClefColor-typed PinPresetOptions.Color property.
            TypeConverter conv = TypeDescriptor.GetConverter(typeof(ClefColor));
            Assert.IsTrue(conv.CanConvertFrom(typeof(string)));
            object? result = conv.ConvertFrom("#B83579");
            Assert.AreEqual(ClefColor.Parse("#B83579"), result);
        }
    }
}
