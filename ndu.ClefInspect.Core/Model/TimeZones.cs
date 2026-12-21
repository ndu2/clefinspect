namespace ndu.ClefInspect.Model
{
    public static class TimeZones
    {
        public static string LogfileDefaultTimeZone => AutoTimeZoneString;
        public static string LocalSystemTimeZoneString => "Local System Time";
        public static string AutoTimeZoneString => "Time Zone of Logfile";
        public static string[] AllTimeZones => utcOffsets;

        private static readonly string[] utcOffsets = [
            "UTC-12:00",
            "UTC-11:00",
            "UTC-10:00",
            "UTC-09:30",
            "UTC-09:00",
            "UTC-08:00",
            "UTC-07:00",
            "UTC-06:00",
            "UTC-05:00",
            "UTC-04:00",
            "UTC-03:30",
            "UTC-03:00",
            "UTC-02:30",
            "UTC-02:00",
            "UTC-01:00",
            "UTC+00:00",
            "UTC+01:00",
            "UTC+02:00",
            "UTC+03:00",
            "UTC+03:30",
            "UTC+04:00",
            "UTC+04:30",
            "UTC+05:00",
            "UTC+05:30",
            "UTC+05:45",
            "UTC+06:00",
            "UTC+06:30",
            "UTC+07:00",
            "UTC+08:00",
            "UTC+08:45",
            "UTC+09:00",
            "UTC+09:30",
            "UTC+10:00",
            "UTC+10:30",
            "UTC+11:00",
            "UTC+12:00",
            "UTC+12:45",
            "UTC+13:00",
            "UTC+13:45",
            "UTC+14:00"
            ];
        public static Dictionary<string, int> UtcOffsetLookup => _utcOffsetLookup;

        private static readonly Dictionary<string, int> _utcOffsetLookup = new()
        {
            {"UTC-12:00",-12*60-00},
            {"UTC-11:00",-11*60-00},
            {"UTC-10:00",-10*60-00},
            {"UTC-09:30",-09*60-30},
            {"UTC-09:00",-09*60-00},
            {"UTC-08:00",-08*60-00},
            {"UTC-07:00",-07*60-00},
            {"UTC-06:00",-06*60-00},
            {"UTC-05:00",-05*60-00},
            {"UTC-04:00",-04*60-00},
            {"UTC-03:30",-03*60-30},
            {"UTC-03:00",-03*60-00},
            {"UTC-02:30",-02*60-30},
            {"UTC-02:00",-02*60-00},
            {"UTC-01:00",-01*60-00},
            {"UTC+00:00",+00*60+00},
            {"UTC+01:00",+01*60+00},
            {"UTC+02:00",+02*60+00},
            {"UTC+03:00",+03*60+00},
            {"UTC+03:30",+03*60+30},
            {"UTC+04:00",+04*60+00},
            {"UTC+04:30",+04*60+30},
            {"UTC+05:00",+05*60+00},
            {"UTC+05:30",+05*60+30},
            {"UTC+05:45",+05*60+45},
            {"UTC+06:00",+06*60+00},
            {"UTC+06:30",+06*60+30},
            {"UTC+07:00",+07*60+00},
            {"UTC+08:00",+08*60+00},
            {"UTC+08:45",+08*60+45},
            {"UTC+09:00",+09*60+00},
            {"UTC+09:30",+09*60+30},
            {"UTC+10:00",+10*60+00},
            {"UTC+10:30",+10*60+30},
            {"UTC+11:00",+11*60+00},
            {"UTC+12:00",+12*60+00},
            {"UTC+12:45",+12*60+45},
            {"UTC+13:00",+13*60+00},
            {"UTC+13:45",+13*60+45},
            {"UTC+14:00",+14*60+00},
        };
    }
}
