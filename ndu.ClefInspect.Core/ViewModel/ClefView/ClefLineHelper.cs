using System.Text;

namespace ndu.ClefInspect.ViewModel.ClefView
{
    public static class ClefLineHelper
    {
        public static void ConcatAddReferences(StringBuilder sb, IList<ClefLineViewModel> sel)
        {
            string? lastFile = null;
            int lastFileId = -1;
            int firstNumber = -1;
            int lastNumber = -1;
            foreach (ClefLineViewModel line in sel)
            {
                if(line.SourceFileName == null)
                {
                    continue;
                }
                if (lastFile != null && lastFileId == line.FileId && lastNumber + 1 == line.LineNumber)
                {
                    lastNumber = line.LineNumber;
                }
                else
                {
                    if (lastFile != null)
                    {
                        App(sb, lastFile, firstNumber, lastNumber);
                    }
                    lastFile = line.SourceFileName;
                    lastFileId = line.FileId;
                    firstNumber = line.LineNumber;
                    lastNumber = firstNumber;
                }
            }
            if(lastFile != null)
            {
                App(sb, lastFile, firstNumber, lastNumber);
            }
        }

        private static void App(StringBuilder sb, string? lastFile, int firstNumber, int lastNumber)
        {
            if (firstNumber == lastNumber)
            {
                sb.AppendLine("@" + lastFile + ":" + firstNumber);
            }
            else
            {
                sb.AppendLine("@" + lastFile + ":" + firstNumber + "-" + lastNumber);
            }
        }
        public static int Compare(ClefLineViewModel x, ClefLineViewModel y)
        {
            if (x.FileId != y.FileId)
            {
                return x.FileId - y.FileId;
            }
            else
            {
                return x.LineNumber - y.LineNumber;
            }
        }
    }
}
