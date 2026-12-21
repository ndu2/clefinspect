using ndu.ClefInspect.Model;
using System.ComponentModel;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Unicode;

namespace ndu.ClefInspect.ViewModel.ClefView
{
    public class ClefLineViewModel : INotifyPropertyChanged
    {
        private readonly ClefViewSettings _settings;
        private readonly string? _messageOneLine;

        private static readonly JsonSerializerOptions _propFormatOneLine = new()
        {
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
            WriteIndented = false
        };

        private static readonly JsonSerializerOptions _propFormatMultiLine = new()
        {
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
            WriteIndented = true
        };

        public ClefLineViewModel(ClefLine line, ClefViewSettings settings)
        {
            ClefLine = line;
            int nl = line.Message?.IndexOf('\n') ?? -1;
            if (nl > 0)
            {
                _messageOneLine = line?.Message?[..(nl - 1)] + " ...";
            }
            else
            {
                _messageOneLine = line.Message;
            }
            _settings = settings;
        }
        public event PropertyChangedEventHandler? PropertyChanged;
        public void NotifySettingsRefTimeStampChanged()
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DeltaTime)));
        }
        public void NotifySettingsLocalTimeChanged()
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Time)));
        }
        public void NotifySettingsOneLineOnlyChanged()
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Message)));
        }
        public void NotifyHiddenChanged()
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Hide)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Hidden)));
        }

        public string? Time
        {
            get
            {
                return _settings.Format(GetTime());
            }
        }
        public string? DeltaTime
        {
            get
            {
                return _settings.FormatDelta(GetTime());
            }
        }

        public ClefLine ClefLine { get; }
        public int FileId => ClefLine.FileId;
        public DateTime? GetTime() => ClefLine.Time;
        public string? Level => ClefLine.Level;


        public enum LevelCategories { Other, Error, Warning, Information }

        public LevelCategories LevelCategory
        {
            get
            {
                string? l = Level;
                if (l != null)
                {
                    if (l.StartsWith('e') || l.StartsWith('E') || l.StartsWith('f') || l.StartsWith('F'))
                        return LevelCategories.Error;
                    if (l.StartsWith('w') || l.StartsWith('W'))
                        return LevelCategories.Warning;
                    if (l.StartsWith('i') || l.StartsWith('I') || l.Length == 0)
                        return LevelCategories.Information;
                }
                return LevelCategories.Other;
            }
        }

        public ClefColor LevelBackground => LevelCategory switch
        {
            LevelCategories.Error => ClefColor.SafetyOrange,
            LevelCategories.Warning => ClefColor.Yellow,
            LevelCategories.Information => ClefColor.LightSkyBlue,
            _ => ClefColor.Window,
        };
        public string? Message => _settings.OneLineOnly ? _messageOneLine : ClefLine.Message;

        public string? MessageMultiline => ClefLine.Message;

        public string? Exception => ClefLine.Exception;
        public string? EventId => ClefLine.EventId;

        public string? JsonFormatted
        {
            get
            {
                return ClefLine?.JsonObject?.ToJsonString(_propFormatMultiLine);
            }
        }

        public IEnumerable<ClefLineViewDetailModel> Details(IEnumerable<ClefViewModel.DataColumnView> properties)
        {
            List<ClefLineViewDetailModel> details = [];
            foreach (ClefViewModel.DataColumnView property in properties)
            {
                details.Add(new ClefLineViewDetailModel(property.Header, this.PropertyMultiline(property.Header)));
            }
            return details;
        }

        public JsonObject? JsonObject => ClefLine.JsonObject;
        public string? Json => ClefLine.Json;

        public bool Pin
        {
            get => ClefLine.Pin;
            set
            {
                if (ClefLine.Pin != value)
                {
                    ClefLine.Pin = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Pin)));
                }
            }
        }
        public bool Hide
        {
            get => ClefLine.Hide;
            set
            {
                if (ClefLine.Hide != value)
                {
                    ClefLine.Hide = value;
                    NotifyHiddenChanged();
                }
            }
        }
        public bool Hidden
        {
            get => ClefLine.Hide || ClefLine.Ignore;
            set
            {
                if (ClefLine.Hide != value)
                {
                    ClefLine.Hide = value;
                    NotifyHiddenChanged();
                }
                if (!value && ClefLine.Ignore && EventId != null)
                {
                    _settings.IgnoredEventId.Remove(EventId);
                }
            }
        }

        public ClefColor PinForeground
        {
            get => ClefLine.PinForeground;
            set
            {
                if (ClefLine.PinForeground != value)
                {
                    ClefLine.PinForeground = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PinForeground)));
                }
            }
        }
        public bool PinPreset
        {
            get => ClefLine.PinPreset.Any(p => p.Enabled);
        }
        public ClefColor PinPresetForeground
        {
            get => ClefLine.PinPreset.FirstOrDefault(p => p.Enabled)?.Color ?? ClefColor.GrayText;
        }

        public string? SourceFileName => ClefLine.SourceFileName;
        public int LineNumber => ClefLine.LineNumber;

        public string? this[string key]
        {
            get
            {
                if (ClefLine?.JsonObject?.TryGetPropertyValue(key, out JsonNode? jsonNode) ?? false)
                {
                    return jsonNode?.ToJsonString(_settings.OneLineOnly ? _propFormatOneLine : _propFormatMultiLine);
                }
                else
                {
                    return null;
                }
            }
        }

        public string? PropertyMultiline(string key)
        {
            if (ClefLine?.JsonObject?.TryGetPropertyValue(key, out JsonNode? jsonNode) ?? false)
            {
                return jsonNode?.ToJsonString(_propFormatMultiLine);
            }
            else
            {
                return null;
            }
        }

        public override string ToString()
        {
            return MainViewSettings.Format(this);
        }

        public string? ToString(IList<string> columns)
        {
            StringBuilder sb = new(MainViewSettings.FormatNoLog(this));
            foreach (string c in columns)
            {
                sb.Append(MainViewSettings.FormatCol(this[c]));
            }
            sb.Append(Message);
            return sb.ToString();
        }
    }
}
