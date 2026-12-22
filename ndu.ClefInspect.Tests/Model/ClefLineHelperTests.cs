using ndu.ClefInspect.Model;
using ndu.ClefInspect.ViewModel;
using ndu.ClefInspect.ViewModel.ClefView;
using System.Text;

namespace ndu.ClefInspect.Tests.Model
{
    [TestClass]
    public class ClefLineHelperTests
    {
        private static readonly ClefViewSettings Settings = new(new MainViewSettings());

        private static ClefLineViewModel L(int fileId, string? file, int line) =>
            new(new ClefLine(fileId, [], file, line), Settings);

        private static string Refs(params ClefLineViewModel[] lines)
        {
            StringBuilder sb = new();
            ClefLineHelper.ConcatAddReferences(sb, lines);
            return sb.ToString().ReplaceLineEndings("\n");
        }

        [TestMethod]
        public void MergesConsecutiveLinesOfOneFile()
        {
            Assert.AreEqual("@a.clef:1-3\n@a.clef:5\n",
                Refs(L(0, "a.clef", 1), L(0, "a.clef", 2), L(0, "a.clef", 3), L(0, "a.clef", 5)));
        }

        [TestMethod]
        public void DoesNotMergeAcrossFilesWithTheSameRefName()
        {
            // different files, same name: line 2 of file 1 does not continue line 1 of file 0
            Assert.AreEqual("@app.clef:1\n@app.clef:2\n",
                Refs(L(0, "app.clef", 1), L(1, "app.clef", 2)));
        }

        [TestMethod]
        public void SkipsLinesWithoutFile()
        {
            Assert.AreEqual("@a.clef:1-2\n",
                Refs(L(0, "a.clef", 1), L(0, null, 2), L(0, "a.clef", 2)));
        }
    }
}
