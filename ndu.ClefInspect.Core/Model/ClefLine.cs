using System.Diagnostics;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Unicode;

namespace ndu.ClefInspect.Model
{
    public class ClefLine(int fileId, JsonObject? line, string? sourceFile, int lineNumber)
    {

        private static readonly JsonSerializerOptions _showUnicode = new()
        {
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
            WriteIndented = false
        };
        private static readonly JsonSerializerOptions _escapeUnicode = new()
        {
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.BasicLatin),
            WriteIndented = false
        };

        private readonly JsonObject? _line = line;
        public ClefLine(int fileId, JsonObject? line, int lineNumber)
            :this(fileId, line, null, lineNumber)
        {
        }

        private static string? Render(JsonObject? line)
        {
            return line?[ClefSchema.MESSAGE_KEY]?.ToString() ?? Render(line?[ClefSchema.MESSAGETEMPLATE_KEY]?.ToString(), line);
        }

        private enum ParseState
        {
            Text,
            Token,
        }

        private static string? Render(string? mt, JsonObject? line)
        {
            if (mt == null || line == null) return null;
            ParseState state = ParseState.Text;
            StringBuilder outString = new();
            int i1 = 0;
            for (int i = 0; i < mt.Length; ++i)
            {
                switch (state)
                {
                    case ParseState.Text:
                        if (mt[i] == '{')
                        {
                            outString.Append(mt[i1..i]);
                            state = ParseState.Token;
                            i1 = i;
                        }
                        break;
                    case ParseState.Token:
                        if (mt[i] == '}')
                        {
                            state = ParseState.Text;
                            string t1 = mt.Substring(i1 + 1, i - i1 - 1);
                            outString.Append(line[t1]?.ToJsonString(_showUnicode) ?? $"{{{t1}}}");
                            i1 = i + 1;
                        }
                        break;
                }
            }
            outString.Append(mt[i1..]);
            return outString.ToString();
        }
        private static DateTime? GetTime(JsonObject? line)
        {
            string? l = line?["@t"]?.ToString();
            if (l != null)
            {
                try
                {
                    DateTime dt = DateTime.Parse(l);
                    return dt;
                }
                catch (Exception e)
                {
                    Debug.WriteLine(e.ToString());
                    return null;
                }
            }
            return null;
        }


        public int FileId { get; } = fileId;

        public string? Level
        {
            get
            {
                return _line?[ClefSchema.LEVEL_KEY]?.ToString() ?? ClefSchema.LEVEL_EMPTY;
            }
        }
        public string? EventId
        {
            get
            {
                return _line?[ClefSchema.EVENTID_KEY]?.ToString();
            }
        }
        public DateTime? Time { get; } = GetTime(line);

        public string? Message { get; } = Render(line);
        public string? Exception
        {
            get
            {
                return _line?[ClefSchema.EXCEPTION_KEY]?.ToString();
            }
        }

        public JsonObject? JsonObject
        {
            get => _line;
        }

        public string? Json
        {
            get
            {
                return _line?.ToJsonString(_escapeUnicode);
            }
        }
        public bool HasPin()
        {
            return Pin || PinPreset.Any(p => p.Enabled);
        }
        public bool Pin { get; set; } = false;
        public ClefColor PinForeground { get; set; } = ClefColor.WindowText;
        public HashSet<PinPreset> PinPreset { get; } = [];
        public bool Ignore { get; set; } = false;
        public bool Hide { get; set; } = false;
        /// <summary>
        /// return the source file name or null, if none
        /// </summary>
        public string? SourceFileName { get; } = sourceFile;
        /// <summary>
        /// return the line number of the event in the source file or -1 if not available
        /// </summary>
        public int LineNumber { get; } = lineNumber;

        public override string ToString()
        {
            return $"{Time};{Level};{Message}";
        }
    }
}
