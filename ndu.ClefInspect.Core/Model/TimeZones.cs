using System.Collections.Frozen;
using System.Collections.ObjectModel;

namespace ndu.ClefInspect.Model
{
    public static class TimeZones
    {
        // keys to store in the configuration, labels to display. Fixed UTC offset uses its name (e.g. "UTC+01:00") as key and label.
        public const string LocalSystemTimeZoneKey = "system";
        public static string LocalSystemTimeZoneLabel => "Local System Time";
        public const string AutoTimeZoneKey = "logfile";
        public static string AutoTimeZoneLabel => "Time Zone of Logfile";
        public static string DefaultTimeZoneKey => LocalSystemTimeZoneKey;

        public static string GetLabel(string key) => key switch
        {
            LocalSystemTimeZoneKey => LocalSystemTimeZoneLabel,
            AutoTimeZoneKey => AutoTimeZoneLabel,
            _ => key
        };

        /// <summary>
        /// names of the selectable fixed UTC offsets (e.g. "UTC+01:00"), ascending
        /// </summary>
        public static IReadOnlyList<string> AllTimeZones => _allTimeZones;
        /// <summary>
        /// UTC offset in minutes by name
        /// </summary>
        public static IReadOnlyDictionary<string, int> UtcOffsetLookup => _utcOffsetLookup;

        // list of all time zone offsets on the earth in minutes
        private static readonly int[] _utcOffsetMinutes = [
            -12 * 60,
            -11 * 60,
            -10 * 60,
            -9 * 60 - 30,
            -9 * 60,
            -8 * 60,
            -7 * 60,
            -6 * 60,
            -5 * 60,
            -4 * 60,
            -3 * 60 - 30,
            -3 * 60,
            -2 * 60 - 30,
            -2 * 60,
            -1 * 60,
            0,
            1 * 60,
            2 * 60,
            3 * 60,
            3 * 60 + 30,
            4 * 60,
            4 * 60 + 30,
            5 * 60,
            5 * 60 + 30,
            5 * 60 + 45,
            6 * 60,
            6 * 60 + 30,
            7 * 60,
            8 * 60,
            8 * 60 + 45,
            9 * 60,
            9 * 60 + 30,
            10 * 60,
            10 * 60 + 30,
            11 * 60,
            12 * 60,
            12 * 60 + 45,
            13 * 60,
            13 * 60 + 45,
            14 * 60,
        ];
        private static readonly ReadOnlyCollection<string> _allTimeZones =
            Array.AsReadOnly(Array.ConvertAll(_utcOffsetMinutes, TimeZoneSource.Format));
        private static readonly FrozenDictionary<string, int> _utcOffsetLookup =
            _utcOffsetMinutes.ToFrozenDictionary(TimeZoneSource.Format);
    }
}
