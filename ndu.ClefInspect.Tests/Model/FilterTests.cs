using System.Text.Json.Nodes;
using ndu.ClefInspect.Model;

namespace ndu.ClefInspect.Tests.Model
{
    [TestClass]
    public class FilterTests
    {
        private static ClefLine Line(string level)
            => new(0, JsonNode.Parse($"{{\"@l\":\"{level}\"}}") as JsonObject, 1);

        private static KeyValuePair<string, int> V(string value, int amount) => new(value, amount);

        private static Filter LevelFilter()
            => new(ClefSchema.LEVEL_KEY, [V("Information", 2), V("Error", 1)]);

        [TestMethod]
        public void AllEnabled_AcceptsAll_AndCreatesAcceptAllMatcher()
        {
            Filter filter = LevelFilter();
            Assert.IsTrue(filter.AcceptsAll);
            Assert.IsFalse(filter.AcceptsNone);
            Assert.IsInstanceOfType(filter.Create(), typeof(MatcherAcceptAll));
        }

        [TestMethod]
        public void DisablingAValue_MatcherAcceptsOnlyEnabled()
        {
            Filter filter = LevelFilter();
            filter.Values.First(v => v.ValueMatcher == "Error").Enabled = false;

            Assert.IsFalse(filter.AcceptsAll);
            IMatcher matcher = filter.Create();
            Assert.IsTrue(matcher.Accept(Line("Information")));
            Assert.IsFalse(matcher.Accept(Line("Error")));
        }

        [TestMethod]
        public void UncheckAll_ThenCheckAll_TogglesAcceptsNoneAndAll()
        {
            Filter filter = LevelFilter();

            filter.UncheckAll();
            Assert.IsTrue(filter.AcceptsNone);
            Assert.IsFalse(filter.AcceptsAll);

            filter.CheckAll();
            Assert.IsTrue(filter.AcceptsAll);
            Assert.IsFalse(filter.AcceptsNone);
        }
    }
}
