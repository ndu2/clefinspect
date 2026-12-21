using ndu.ClefInspect.Model;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text;
using System.Windows.Input;

namespace ndu.ClefInspect.ViewModel.ClefView
{
    public partial class ClefViewModel : INotifyPropertyChanged
    {
        private readonly ClefViewSettings _settings;

        public ReadOnlyCollection<PinPreset> PinPresets => Clef.PinPresets;

        private readonly Dictionary<string, Filter> _filters;
        private readonly ObservableCollection<DataColumnView> _dataColumns;
        private readonly FilterTaskManager _filterTaskManager;
        private TextFilter? _textFilter;
        private int _selectedIndex;
        private bool _calculationRunning;
        private double _colWidthEvtListStar;
        private double _colWidthDetailsStar;

        public ClefViewModel(List<FileInfo> fileInfos, MainViewSettings settings)
            : this((pinPresets) => new Clef(fileInfos, pinPresets), settings)
        {
        }
        public ClefViewModel(string json, MainViewSettings settings)
            : this((pinPresets) => new ClefString(json, pinPresets), settings)
        {
        }
        private ClefViewModel(Func<ReadOnlyCollection<PinPreset>, IClef> clefFactoryMethod, MainViewSettings settings)
        {
            _settings = new ClefViewSettings(settings);

            List<PinPreset> pinPresets = [];
            foreach (Configuration.PinPresetOptions p in _settings.PinPresets)
            {
                PinPreset pp = new(p);
                PropertyChangedEventManager.AddHandler(pp, (s, e) => Reload(new LinesChangedEventArgs(LinesChangedEventArgs.LinesChangedEventArgsAction.Reset), true), nameof(pp.Enabled));
                pinPresets.Add(pp);
            }
            _filters = [];
            _dataColumns = [];
            _filterTaskManager = new FilterTaskManager(this, _settings);
            _calculationRunning = false;
            DetailViewInit();
            PropertyChangedEventManager.AddHandler(_settings, OnSessionSettingsLocalTimeChanged, nameof(_settings.LocalTime));
            PropertyChangedEventManager.AddHandler(_settings, OnSessionSettingsLocalTimeChanged, nameof(_settings.SourceTimeZoneConfig));
            PropertyChangedEventManager.AddHandler(_settings, OnSessionSettingsLocalTimeChanged, nameof(_settings.SourceTimeZoneAutoDetected));
            PropertyChangedEventManager.AddHandler(_settings, OnSessionSettingsOneLineOnlyChanged, nameof(_settings.OneLineOnly));
            PropertyChangedEventManager.AddHandler(_settings, OnSessionSettingsDetailViewChanged, nameof(_settings.DetailView));
            PropertyChangedEventManager.AddHandler(_settings, OnSessionSettingsDetailViewChanged, nameof(_settings.DetailViewFraction));
            PropertyChangedEventManager.AddHandler(_settings, OnSessionSettingsTextSearchMsgOnlyChanged, nameof(_settings.TextSearchMsgOnly));
            PropertyChangedEventManager.AddHandler(_settings, OnViewSettingsRefTimeStampChanged, nameof(_settings.RefTimeStamp));
            CollectionChangedEventManager.AddHandler(_settings.IgnoredEventId, (_, _) => Reload(new LinesChangedEventArgs(LinesChangedEventArgs.LinesChangedEventArgsAction.Reset), false));
            PropertyChangedEventManager.AddHandler(_settings, (_, _) => Reload(), nameof(_settings.ShowPinned));
            PropertyChangedEventManager.AddHandler(_settings, (_, _) => Reload(), nameof(_settings.ShowFiltered));
            PropertyChangedEventManager.AddHandler(_settings, (_, _) => Reload(), nameof(_settings.ShowHiddenEvents));
            PropertyChangedEventManager.AddHandler(_settings, (_, _) => Reload(), nameof(_settings.FilterAll));
            Clef = clefFactoryMethod(new ReadOnlyCollection<PinPreset>(pinPresets));
            ClefLines = new FilteredClef(_settings);
            Filters = [];
            ClearTextFilter = new ClearTextFilterCommand(this);
            ApplyFilter = new ApplyFilterCommand(this);
            FiltersMenu = new FiltersMenuCommand(this);
            ColumnsMenu = new ColumnsMenuCommand(this);
            HideAllEventIds = new HideAllEventIdsCommand(this);
            Clef.LinesChanged += Reload;
            Search = new SearchCommand(this);
        }

        public ClefViewSettings Settings => _settings;

        public bool CalculationRunning
        {
            get => _calculationRunning;
            set
            {
                if (value != _calculationRunning)
                {
                    _calculationRunning = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CalculationRunning)));
                }
            }
        }

        private void OnSessionSettingsLocalTimeChanged(object? sender, PropertyChangedEventArgs e)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DatePosition)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DateInfo)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TimeZoneInfo)));
            foreach (ClefLineViewModel lvm in ClefLines)
            {
                lvm.NotifySettingsLocalTimeChanged();
            }
        }

        private void OnSessionSettingsOneLineOnlyChanged(object? sender, PropertyChangedEventArgs e)
        {
            foreach (ClefLineViewModel lvm in ClefLines)
            {
                lvm.NotifySettingsOneLineOnlyChanged();
            }
        }

        private void OnViewSettingsRefTimeStampChanged(object? sender, PropertyChangedEventArgs e)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DatePosition)));
            foreach (ClefLineViewModel lvm in ClefLines)
            {
                lvm.NotifySettingsRefTimeStampChanged();
            }
        }
        private void OnSessionSettingsDetailViewChanged(object? sender, PropertyChangedEventArgs e)
        {
            OnSessionSettingsDetailViewChanged();
        }

        private void OnSessionSettingsDetailViewChanged()
        {
            DetailViewInit();
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DetailsVisible)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ColWidthEvtListStar)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ColWidthDetailsStar)));
        }

        private void DetailViewInit()
        {
            double eventSize = _settings.DetailView ? (1.0 - _settings.DetailViewFraction) : 1.0;
            _colWidthEvtListStar = eventSize;
            _colWidthDetailsStar = 1.0 - eventSize;
        }
        public void DetailViewUpdate(double value)
        {
            if (value < 0.1)
            {
                if (_settings.DetailView)
                {
                    _settings.DetailView = false;
                }
                else if (value > 0.0)
                {
                    // completely close details view
                    OnSessionSettingsDetailViewChanged();
                }
            }
            else
            {
                if (value > 1.0) value = 1.0;
                _settings.DetailView = true;
                _settings.DetailViewFraction = value;
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        public event Action<bool>? Reloaded;
        public event Action? DataColumnEnabledChanged;
        public void NotifyDataColumnEnabledChanged()
        {
            DataColumnEnabledChanged?.Invoke();
        }
        public enum UserAction { Copy, CopyClef, CopyRefs, Pin, Unpin, Hide, HideAllFromSelected, Show, ToggleIgnoreFilter, ToggleIgnorePinned, ToggleShowHiddenEvents, ToggleFilterAll, FocusFilter, FocusSearch };
        public delegate void UserActionEvent(UserAction userAction, object? parameter);
        public event UserActionEvent? UserActionHandler;
        public void DoUserAction(UserAction userAction, object? parameter)
        {
            UserActionHandler?.Invoke(userAction, parameter);
        }

        public void DoClose()
        {
            Clef.LinesChanged -= Reload;
            Clef.Dispose();
            ClefLines.Clear();
        }

        private void Reload(object? sender, LinesChangedEventArgs e)
        {
            if (e.Action != LinesChangedEventArgs.LinesChangedEventArgsAction.None)
            {
                Reload(e, false);
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DateInfo)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FileInfo)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DataColumns)));
            }
        }


        private void Reload()
        {
            Reload(new LinesChangedEventArgs(LinesChangedEventArgs.LinesChangedEventArgsAction.Reset), false);
        }

        private void BrowseTo(SearchDirection dir, String? text)
        {
            _filterTaskManager.BrowseTo(dir, text,
                onChanged: (selectedIndex) =>
                {
                    SelectedIndex = selectedIndex;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DateInfo)));
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FileInfo)));
                    Reloaded?.Invoke(true);
                    CalculationRunning = false;
                });
        }

        private void Reload(LinesChangedEventArgs e, bool pinPresetChanged)
        {
            bool newFilters = false;
            foreach (var p in Clef.Properties)
            {
                if (!_filters.TryGetValue(p.Key, out Filter? value))
                {
                    Filter filter = new(p.Key, p.Value.Item2);
                    PropertyChangedEventManager.AddHandler(filter, (s, e) => { Reload(); }, nameof(filter.Values));
                    _filters.Add(p.Key, filter);
                    ClefFilterViewModel clefFilterViewModel = new(p.Value.Item1, filter, true);
                    PropertyChangedEventManager.AddHandler(clefFilterViewModel, (s, e) => { NotifyVisibleFiltersChanged(); }, nameof(clefFilterViewModel.Visible));
                    Filters.Add(clefFilterViewModel);
                    newFilters = true;
                }
                else
                {
                    value.Update(p.Value.Item2);
                }
            }
            foreach (var p in Clef.Data)
            {
                if (!_filters.TryGetValue(p.Key, out Filter? value))
                {
                    Filter filter = new(p.Key, p.Value);
                    PropertyChangedEventManager.AddHandler(filter, (s, e) => { Reload(); }, nameof(filter.Values));
                    _filters.Add(p.Key, filter);
                    ClefFilterViewModel clefFilterViewModel = new(p.Key, filter, Settings.IsVisibleFilterByDefault(p.Key));
                    PropertyChangedEventManager.AddHandler(clefFilterViewModel, (s, e) => { NotifyVisibleFiltersChanged(); }, nameof(clefFilterViewModel.Visible));
                    Filters.Add(clefFilterViewModel);
                    var dataColumnView = new DataColumnView(p.Key, Settings.IsVisibleColumnByDefault(p.Key));
                    PropertyChangedEventManager.AddHandler(dataColumnView, (s, e) => { NotifyDataColumnEnabledChanged(); }, nameof(dataColumnView.Enabled));
                    _dataColumns.Add(dataColumnView);
                    newFilters = true;
                }
                else
                {
                    value.Update(p.Value);
                }
            }
            if (newFilters)
            {
                NotifyVisibleFiltersChanged();
                NotifyDataColumnEnabledChanged();
            }

            List<IMatcher> matchers = CreateMatchers();
            CalculationRunning = true;
            _filterTaskManager.Filter(matchers: matchers,
                action: e.Action,
                pinPresetChanged: pinPresetChanged,
                detectTimeZone: Settings.SourceTimeZoneAutoDetected == null,
                onChanged: (selectedIndex, forceChange, tz) =>
                 {
                     if (tz != null)
                     {
                         Settings.SourceTimeZoneAutoDetected = tz;
                     }
                     if (forceChange)
                     {
                         // force PropertyChangedEventArgs associated with SelectedIndex
                         _selectedIndex = -1;
                     }
                     SelectedIndex = selectedIndex;
                     PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DateInfo)));
                     PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FileInfo)));
                     Reloaded?.Invoke(forceChange);
                     CalculationRunning = false;
                 });
        }

        public ObservableCollection<DataColumnView> DataColumns => _dataColumns;

        private List<IMatcher> CreateMatchers()
        {
            List<IMatcher> matchers = [];
            foreach (IFilter v in _filters.Values)
            {
                if (!v.AcceptsAll)
                {
                    matchers.Add(v.Create());
                }
            }
            if (null != _textFilter && !_textFilter.AcceptsAll)
            {
                matchers.Add(_textFilter.Create());
            }

            return matchers;
        }
        public IClef Clef { get; }
        public string FilePath
        {
            get
            {
                StringBuilder sb = new();
                foreach (FileInfo fi in Clef.File)
                {
                    if (sb.Length > 0)
                    {
                        sb.Append("; ");
                    }
                    sb.Append(fi.FullName);
                }
                return sb.ToString();
            }
        }
        public string FileInfo
        {
            get
            {
                return $"Log Entries displayed: {ClefLines.Count} (Total {Clef.Count}, Files {Clef.File.Count}, Size last file {ClefViewSettings.FormatFileSize(Clef.SeekPos)})";
            }
        }
        public string DateInfo
        {
            get
            {
                string? from = ClefLines.FirstOrDefault()?.Time;
                string? to = ClefLines.LastOrDefault()?.Time;
                if (from != null && to != null)
                {
                    return $"Range from {from} to {to}";
                }
                else
                {
                    return "";
                }
            }
        }

        public string TimeZoneInfo
        {
            get
            {
                if (Settings.LocalTime && Settings.SourceTimeZoneConfig == TimeZones.AutoTimeZoneKey && Settings.SourceTimeZoneAutoDetected != null)
                {
                    return "Using " + TimeZones.AutoTimeZoneLabel + " "+ Settings.SourceTimeZoneAutoDetected.Name;
                }
                else if (Settings.LocalTime && Settings.SourceTimeZoneConfig == TimeZones.AutoTimeZoneKey)
                {
                    return "Could not detect " + TimeZones.AutoTimeZoneLabel + ". Using Local System Time";
                }
                else if(Settings.SourceTimeZoneAutoDetected != null)
                {
                    return TimeZones.AutoTimeZoneLabel + ": " + Settings.SourceTimeZoneAutoDetected.Name;
                }
                else
                {
                    return String.Empty;
                }
            }
        }

        public FilteredClef ClefLines { get; set; }

        public bool AutoUpdate { get; set; }
        public ObservableCollection<ClefFilterViewModel> Filters { get; set; }
        public IEnumerable<ClefFilterViewModel> VisibleFilters
        {
            get
            {
                return Filters.Where(f => f.Visible);
            }
        }
        private void NotifyVisibleFiltersChanged()
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(VisibleFilters)));
        }
        private void OnSessionSettingsTextSearchMsgOnlyChanged(object? sender, PropertyChangedEventArgs e)
        {
            _textFilter?.TextSearchMsgOnly = Settings.TextSearchMsgOnly;
        }
        public string? TextFilter
        {
            get => _textFilter?.FilterString;
            set
            {
                if (value != _textFilter?.FilterString)
                {
                    _textFilter = new(value, Settings.TextSearchMsgOnly);
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TextFilter)));
                }
            }
        }
        public string? TextSearch
        {
            get;
            set
            {
                if (value != field)
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TextSearch)));
                }
            }
        }
        public double ColWidthEvtListStar => _colWidthEvtListStar;
        public double ColWidthDetailsStar => _colWidthDetailsStar;
        public bool DetailsVisible => _settings.DetailView;

        public ICommand ClearTextFilter { get; }

        public ICommand ApplyFilter { get; }
        public ICommand FiltersMenu { get; }
        public ICommand ColumnsMenu {  get; }
        public ICommand HideAllEventIds { get; }
        public ICommand Search { get; }

        public ClefLineViewModel? SelectedItem
        {
            get
            {
                if (SelectedIndex < 0 || SelectedIndex >= ClefLines.Count)
                {
                    return null;
                }
                return ClefLines[SelectedIndex];
            }
        }
        public IEnumerable<ClefLineViewDetailModel> SelectedItemDetails
        {
            get
            {
                return SelectedItem?.Details(DataColumns) ?? [];
            }
        }

        public double VerticalOffset { get; set; }
        public double HorizontalOffset { get; set; }

        public int SelectedIndex
        {
            get => _selectedIndex;
            set
            {
                if (_selectedIndex != value)
                {
                    _selectedIndex = value;
                    _settings.RefTimeStamp = ClefLines.ElementAtOrDefault(_selectedIndex)?.GetTime();
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedIndex)));
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedItem)));
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedItemDetails)));
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DatePosition)));
                }
            }
        }

        public string? DatePosition
        {
            get
            {
                return _settings.Format(_settings.RefTimeStamp);
            }
            set
            {
                if (value == null)
                {
                    _settings.RefTimeStamp = null;
                }
                else
                {
                    DateTime dt = _settings.Parse(value);
                    _settings.RefTimeStamp = dt;

                    int i = 0;
                    for (; i < ClefLines.Count; i++)
                    {
                        if (ClefLines[i].GetTime() > dt)
                        {
                            break;
                        }
                    }
                    _selectedIndex = i - 1;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedIndex)));
                    Reloaded?.Invoke(true);
                }
            }
        }
    }
}
