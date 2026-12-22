using ndu.ClefInspect.Model;
using ndu.ClefInspect.ViewModel.ClefView;
using System.Collections.ObjectModel;
using System.Globalization;

namespace ndu.ClefInspect.ViewModel
{
    public class MainViewSettings
    {
        private readonly Configuration _configuration;
        private static readonly IFormatProvider timeFormatLocal = CultureInfo.CurrentCulture.DateTimeFormat;
        private static readonly string timeFormatUtc = CultureInfo.InvariantCulture.DateTimeFormat.UniversalSortableDateTimePattern;
        private static readonly string timeFormatSource = "yyyy'-'MM'-'dd HH':'mm':'ss";
        public MainViewSettings()
        {
            // load defaults
            _configuration = new Configuration();
            RecentFiles = _configuration.Session.Files;
            PinPresets = _configuration.PinPresets.AsReadOnly();
            HideEventIds = _configuration.EventSettings.HideEventIds.AsReadOnly();
        }
        public ReadOnlyCollection<Configuration.PinPresetOptions> PinPresets { get; }
        public ReadOnlyCollection<string> HideEventIds { get; }
        public Configuration.ViewSettingsOptions ViewSettings => _configuration.ViewSettings;
        public bool CanPersist => _configuration.ClefFeatures.WriteableConfig;

        public void AddRecentFile(List<FileInfo> fileNames)
        {
            List<string> names = [.. fileNames.Select(fn => fn.FullName)];
            string recentEntry = String.Join(Fsep, names);
            // Remove (if available) and insert at 0 to re-order the recent files list.
            // Both are slow (log(n)), but as there are not much entries in the array, this poses no problem.
            _configuration.Session.Files.Remove(recentEntry);
            _configuration.Session.Files.Insert(0, recentEntry);
            while (_configuration.Session.Files.Count >= _configuration.Session.MaxFiles)
            {
                _configuration.Session.Files.RemoveAt(_configuration.Session.Files.Count - 1);
            }
            Persist();
        }

        public void ClearRecentFiles()
        {
            _configuration.Session.Files.Clear();
            Persist();
        }
        public ObservableCollection<string> RecentFiles { get; }
        public void Persist()
        {
            if (CanPersist)
            {
                _configuration.Write();
            }
        }
        public static string LevelWidthText => "WARNINGW";
        public static string DefaultColWidthText => "WWWWWWWWWWWWWWWWWWWWWW";
        public static string DeltaWidthText => "WWWWWW";
        private static string ClefLineFormatString { get; }
        private static string ClefLineNoLogFormatString { get; }
        private static string ClefColFormatString { get; }

        static MainViewSettings()
        {
            DateWidthText = new DateTime(2000, 12, 31).ToString(timeFormatUtc) + "+00:WW";
            ClefLineFormatString = "{0,-" + DateWidthText.Length + "} {1,-" + LevelWidthText.Length + "} {2}";
            ClefLineNoLogFormatString = "{0,-" + DateWidthText.Length + "} {1,-" + LevelWidthText.Length + "}";
            ClefColFormatString = "{0,-" + DefaultColWidthText.Length + "}";
        }

        public static readonly string PinWidthText = "NNNNNNN";
        public static readonly char Fsep = '|';

        public static string DateWidthText { get; }

        public static string? Format(DateTime? dt, bool localTime, TimeZoneSource? tz)
        {
            if (dt == null)
            {
                return null;
            }
            if (localTime && tz == null)
            {
                return dt.Value.ToString(timeFormatLocal);
            }
            else if (localTime && tz != null)
            {
                return dt.Value.ToUniversalTime().AddMinutes(tz.TzMinutes).ToString(timeFormatSource)+tz.NameShort;
            }
            else
            {
                return dt.Value.ToUniversalTime().ToString(timeFormatUtc);
            }
        }

        /// <summary>
        /// Parses a timestamp entered by the user, the counterpart of <see cref="Format(DateTime?, bool, TimeZoneSource?)"/>.
        /// An explicit offset or 'Z' in the input is honored. Without one, the input is
        /// interpreted in the time zone that is currently displayed (UTC, the given source
        /// time zone or the local system time zone).
        /// </summary>
        /// <returns>the time as local time, like the event timestamps</returns>
        /// <exception cref="FormatException">the input is not a valid timestamp</exception>
        public static DateTime Parse(string s, bool localTime, TimeZoneSource? tz)
        {
            DateTime dt = DateTime.Parse(s, CultureInfo.CurrentCulture, DateTimeStyles.RoundtripKind | DateTimeStyles.AllowWhiteSpaces);
            if (dt.Kind == DateTimeKind.Unspecified)
            {
                if (!localTime)
                {
                    dt = DateTime.SpecifyKind(dt, DateTimeKind.Utc);
                }
                else if (tz != null)
                {
                    dt = DateTime.SpecifyKind(dt.AddMinutes(-tz.TzMinutes), DateTimeKind.Utc);
                }
                else
                {
                    dt = DateTime.SpecifyKind(dt, DateTimeKind.Local);
                }
            }
            return dt.ToLocalTime();
        }
        public static string Format(ClefLineViewModel line)
        {
            return string.Format(ClefLineFormatString, line.Time, line.Level, line.Message);
        }
        public static string FormatNoLog(ClefLineViewModel line)
        {
            return string.Format(ClefLineNoLogFormatString, line.Time, line.Level);
        }
        public static string FormatCol(string? data)
        {
            return string.Format(ClefColFormatString, data);
        }
    }
}
