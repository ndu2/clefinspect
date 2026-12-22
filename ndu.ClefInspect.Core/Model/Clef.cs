using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text;
using System.Text.Json.Nodes;
using static ndu.ClefInspect.Model.LinesChangedEventArgs;

namespace ndu.ClefInspect.Model
{
    public class Clef : IClef
    {
        private const int FileRefreshDelayMs = 500;
        private const int BufferSize = 10 * 1024 * 1024;
        private const int UiRefreshDelayMs = 250;
        private volatile bool _disposedValue;
        private readonly ClefLockedList _lines = new();
        private readonly ConcurrentDictionary<string, (string, ConcurrentDictionary<string, int>)> _properties = new();
        private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, int>> _data = new();

        private int _filePos;
        private long _seekPos;
        /// <summary>
        /// line number of the last line read from the current file (1-based, counts skipped lines too)
        /// </summary>
        private int _lineNumber;
        /// <summary>
        /// an over-long line reached EOF without newline: skip the rest of it on the next scan
        /// </summary>
        private bool _skipLine;
        private readonly Timer _timer;
        /// <summary>
        /// 1 while a scan runs. The timer starts a new callback even when the previous one is still running
        /// (e.g. AutoUpdate toggled during a long first scan); that callback is skipped.
        /// </summary>
        private int _scanning;
        private bool _autoUpdate;
        private bool _fileOk;

        private byte[] bytes = new byte[BufferSize];
        private byte[] temp = new byte[BufferSize];
        private int _bytesAvail = 0;

        private readonly Dictionary<string, string> _indexableProperties = new()
        {
            {ClefSchema.LEVEL_KEY,"Level"},
        };

        public Clef(List<FileInfo> files, ReadOnlyCollection<PinPreset> pinPresets)
        {
            File = files;
            PinPresets = pinPresets;
            _seekPos = 0;
            _autoUpdate = true;
            _fileOk = true;
            _filePos = 0;
            _timer = new Timer(Scan, this, 0, Timeout.Infinite);
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public event LinesChangedEventHandler? LinesChanged;

        public List<FileInfo> File { get; }

        public string Title
        {
            get
            {
                if (File.Count == 1)
                {
                    return File[0].Name;
                }
                else
                {
                    return "multiple";

                }
            }
        }

        public long SeekPos { get => _seekPos; }

        public IList<ClefLine> ViewFrom(int first) => _lines.ViewFrom(first);

        public int Count => _lines.Count;

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposedValue)
            {
                if (disposing)
                {
                    AutoUpdate = false;
                    _timer.Dispose();
                }
                _lines.Clear();
                _properties.Clear();
                _data.Clear();
                bytes = [];
                temp = [];
                _disposedValue = true;
            }
        }

        ~Clef()
        {
            // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
            Dispose(disposing: false);
        }

        public void Dispose()
        {
            // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }

        public ConcurrentDictionary<string, (string, ConcurrentDictionary<string, int>)> Properties { get => _properties; }
        public ConcurrentDictionary<string, ConcurrentDictionary<string, int>> Data { get => _data; }
        public bool AutoUpdate
        {
            get => _autoUpdate;
            set
            {
                if (_autoUpdate != value)
                {
                    _autoUpdate = value;
                    if (AutoUpdate)
                    {
                        _timer.Change(FileRefreshDelayMs, Timeout.Infinite);
                    }
                    else
                    {
                        _timer.Change(Timeout.Infinite, Timeout.Infinite);
                    }
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AutoUpdate)));
                }
            }
        }
        public bool FileOk
        {
            get => _fileOk;
            set
            {
                if (_fileOk != value)
                {
                    _fileOk = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FileOk)));
                }
            }
        }

        public ReadOnlyCollection<PinPreset> PinPresets { get; internal set; }

        private void Scan(object? _)
        {
            if (Interlocked.Exchange(ref _scanning, 1) == 1)
            {
                // a scan is running, do nothing
                return;
            }
            try
            {
                Scan();
            }
            finally
            {
                Volatile.Write(ref _scanning, 0);
            }
        }

        private void Scan()
        {
            if (_disposedValue)
            {
                return;
            }
            // scan all files, refresh on the latest only
            for (; _filePos < File.Count && !_disposedValue; ++_filePos)
            {
                _seekPos = 0;
                _bytesAvail = 0;
                _lineNumber = 0;
                _skipLine = false;
                Scan(File[_filePos], _filePos, (args) => { LinesChanged?.Invoke(this, args); });
            }
            (bool fileok, bool tracking) = Scan(File[^1], File.Count - 1, (args) => { LinesChanged?.Invoke(this, args); });
            if (_disposedValue)
            {
                // closed while scanning: no more UI calls
                return;
            }

            if (!tracking)
            {
                UiDispatcher.Instance.Invoke(() => { AutoUpdate = false; });
            }
            if (fileok != FileOk)
            {
                UiDispatcher.Instance.Invoke(() => { FileOk = fileok; });
            }
            try
            {
                _timer.Change(AutoUpdate ? FileRefreshDelayMs : Timeout.Infinite, Timeout.Infinite);
            }
            catch (ObjectDisposedException)
            {
                // timer can be disposed during Scan(), in this case _timer.Change will throw ObjectDisposedException
            }
        }

        public class TimedUiUpdate(int ms, Action<LinesChangedEventArgs> uiUpdate)
        {
            private readonly int _ms = ms;
            private readonly Action<LinesChangedEventArgs> _uiUpdate = uiUpdate;
            DateTime _time = DateTime.Now;
            private bool _updateRunning = false;
            private LinesChangedEventArgsAction _uiUpdateAction = LinesChangedEventArgsAction.None;

            public void ForceUpdate(Action preAction)
            {
                preAction();
                UiDispatcher.Instance.Invoke(() => { _uiUpdate(new LinesChangedEventArgs(_uiUpdateAction)); });
                _uiUpdateAction = LinesChangedEventArgsAction.None;
            }
            public void CheckAndUpdate(Action preAction)
            {
                DateTime now = DateTime.Now;
                if (!_updateRunning && (now - _time).TotalMilliseconds > _ms)
                {
                    _time = now;
                    preAction();
                    _updateRunning = true;
                    LinesChangedEventArgsAction uiUpdateAction = _uiUpdateAction;
                    UiDispatcher.Instance.BeginInvoke(() =>
                    {
                        _uiUpdate(new LinesChangedEventArgs(uiUpdateAction));
                        _updateRunning = false;
                    });
                    _uiUpdateAction = LinesChangedEventArgsAction.None;
                }
            }
            public void Notify(LinesChangedEventArgsAction uiUpdateAction)
            {
                _uiUpdateAction = Union(_uiUpdateAction, uiUpdateAction);
            }
        }

        private (bool, bool) Scan(FileInfo file, int fileId, Action<LinesChangedEventArgs> uiUpdate)
        {
            TimedUiUpdate uiUpdateTimer = new(UiRefreshDelayMs, uiUpdate);
            try
            {
                file.Refresh();
                if (file.Exists)
                {
                    if (_seekPos < 0)
                    {
                        _seekPos = 0;
                        _lines.Clear();
                        _lineNumber = 0;
                        _skipLine = false;
                        uiUpdateTimer.Notify(LinesChangedEventArgsAction.Reset);
                    }
                    if (file.Length == _seekPos)
                    {
                        return (true, true);
                    }
                    if (file.Length < _seekPos)
                    {
                        _seekPos = -1;
                        _bytesAvail = 0;
                        return (true, false);
                    }
                    int bytesAvailPref = _bytesAvail;

                    using FileStream fileStream = System.IO.File.Open(file.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    fileStream.Seek(_seekPos, SeekOrigin.Begin);
                    if (_skipLine)
                    {
                        // rest of an over-long line (counted already)
                        bool newline = SkipToNextLine(fileStream);
                        _seekPos = fileStream.Position;
                        if (!newline)
                        {
                            return (true, true);
                        }
                        _skipLine = false;
                    }
                    int bytesRead;
                    int start = 0;
                    while ((bytesRead = fileStream.Read(bytes, _bytesAvail, bytes.Length - _bytesAvail)) > 0)
                    {
                        long pos = _seekPos - _bytesAvail;
                        start = 0;
                        _bytesAvail += bytesRead;
                        for (int i = 0; i < _bytesAvail; ++i)
                        {
                            if (bytes[i] == '\n')
                            {
                                int endline = i;
                                if (i > 0 && bytes[i - 1] == '\r')
                                {
                                    endline--;
                                }
                                if (bytesAvailPref > 0)
                                {
                                    if (bytesAvailPref != endline)
                                    {
                                        JsonObject? logline = Scan(bytes, start, endline);
                                        _lines.ReplaceLast(CreateClefLine(fileId, logline, file.Name, _lineNumber));
                                        uiUpdateTimer.Notify(LinesChangedEventArgsAction.Reset);
                                    }
                                    bytesAvailPref = 0;
                                }
                                else
                                {
                                    JsonObject? logline = Scan(bytes, start, endline);
                                    _lines.Add(CreateClefLine(fileId, logline, file.Name, ++_lineNumber));
                                    uiUpdateTimer.Notify(LinesChangedEventArgsAction.Add);
                                }
                                start = i + 1;
                            }
                        }
                        if (start == 0 && _bytesAvail == bytes.Length)
                        {
                            // buffer full without newline: log line too long. Skip it, but count it.
                            // A partial line from the last scan is counted already.
                            if (bytesAvailPref > 0)
                            {
                                bytesAvailPref = 0;
                            }
                            else
                            {
                                ++_lineNumber;
                            }
                            _bytesAvail = 0;
                            // without newline up to EOF the line is still being written: skip the rest later
                            _skipLine = !SkipToNextLine(fileStream);
                        }
                        else
                        {
                            _bytesAvail -= start;
                            Array.Copy(bytes, start, temp, 0, _bytesAvail);
                            Array.Copy(temp, bytes, _bytesAvail);
                        }
                        _seekPos = fileStream.Position;
                        uiUpdateTimer.CheckAndUpdate(FillDefaultFilterStats);
                    }
                    if (_bytesAvail > 0)
                    {
                        bool replaceLast = bytesAvailPref > 0;
                        if (replaceLast)
                        {
                            // replace last entry
                            bytesAvailPref = 0;
                        }
                        // end of file. add rest in case there is no newline at the end
                        JsonObject? logline = Scan(bytes, start, start + _bytesAvail);
                        ClefLine line = new(fileId, logline, file.Name, replaceLast ? _lineNumber : ++_lineNumber);
                        if (replaceLast)
                        {
                            _lines.ReplaceLast(line);
                            uiUpdateTimer.Notify(LinesChangedEventArgsAction.Reset);
                        }
                        else
                        {
                            _lines.Add(line);
                            uiUpdateTimer.Notify(LinesChangedEventArgsAction.Add);
                        }
                        Array.Copy(bytes, start, temp, 0, _bytesAvail);
                        Array.Copy(temp, bytes, _bytesAvail);
                    }
                }
                else
                {
                    return (false, false);
                }
            }
            catch (Exception e)
            {
                _lines.Add(new ClefLine(fileId, [new KeyValuePair<string, JsonNode?>(ClefSchema.MESSAGE_KEY, JsonValue.Create(e.ToString()))], _lineNumber + 1));
                uiUpdateTimer.Notify(LinesChangedEventArgsAction.Reset);
            }
            finally
            {
                uiUpdateTimer.ForceUpdate(FillDefaultFilterStats);
            }
            return (true, true);
        }

        /// <summary>
        /// reads up to and including the next newline
        /// </summary>
        /// <returns>false if EOF was reached first</returns>
        private static bool SkipToNextLine(FileStream fileStream)
        {
            int dat;
            do
            {
                dat = fileStream.ReadByte();
            } while (dat >= 0 && dat != '\n');
            return dat == '\n';
        }

        private void FillDefaultFilterStats()
        {
            int anz = _lines.Count;
            foreach (var filter in Properties)
            {
                int tot = filter.Value.Item2.Aggregate(0, (i, j) => i + j.Value, x => x);
                int missing = anz - tot;
                if (missing > 0)
                {
                    filter.Value.Item2.AddOrUpdate("", missing, (s, i) => { return i + missing; });
                }
            }
            foreach (var filter in Data)
            {
                int tot = filter.Value.Aggregate(0, (i, j) => i + j.Value, x => x);
                int missing = anz - tot;
                if (missing > 0)
                {
                    filter.Value.AddOrUpdate("", missing, (s, i) => { return i + missing; });
                }
            }
        }

        private JsonObject? Scan(byte[] bytes, int start, int endline)
        {
            try
            {
                string line = Encoding.UTF8.GetString(bytes, start, endline - start);
                if (!(line[0] == '{') && line[^1] == '}')
                {
                    return
                    [
                        new KeyValuePair<string, JsonNode?>(ClefSchema.MESSAGE_KEY, JsonValue.Create(line))
                    ];
                }
                JsonObject? logline = JsonNode.Parse(line) as JsonObject;

                if (logline != null)
                {
                    foreach (KeyValuePair<string, JsonNode?> kv in logline)
                    {
                        {
                            if (_indexableProperties.ContainsKey(kv.Key) && kv.Value is JsonValue value)
                            {
                                (string, ConcurrentDictionary<string, int>) values = _properties.GetOrAdd(kv.Key, (k) =>
                                {
                                    ConcurrentDictionary<string, int> newSet = new();
                                    return (_indexableProperties[k], newSet);


                                });
                                values.Item2.AddOrUpdate(value.ToString(), 1, (s, c) => c + 1);
                            }
                        }
                        {
                            if (((kv.Key.Length >= 1 && kv.Key[0] != '@') || (kv.Key.Length >= 2 && kv.Key[1] == '@')) && kv.Value != null)
                            {
                                ConcurrentDictionary<string, int> values = _data.GetOrAdd(kv.Key, (k) =>
                                {
                                    ConcurrentDictionary<string, int> newSet = new();
                                    return newSet;
                                });
                                values.AddOrUpdate(kv.Value.ToString(), 1, (s, c) => c + 1);
                            }
                        }
                    }
                }
                return logline;
            }
            catch (Exception ex)
            {
                return
                [
                    new KeyValuePair<string, JsonNode?>(ClefSchema.MESSAGE_KEY, JsonValue.Create(ex.Message))
                ];
            }
        }

        private ClefLine CreateClefLine(int fileId, JsonObject? logline, string file, int line)
        {
            ClefLine clefLine = new(fileId, logline, file, line);

            foreach (PinPreset pinPreset in PinPresets)
            {
                foreach (string s in pinPreset.SearchText)
                {
                    if (clefLine.Message?.Contains(s, StringComparison.InvariantCultureIgnoreCase) ?? false)
                    {
                        clefLine.PinPreset.Add(pinPreset);
                        break;
                    }
                }
            }
            return clefLine;
        }

    }
}
