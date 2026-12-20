namespace ndu.ClefInspect.Model
{
    /// <summary>
    /// Time Zone offset of the source logfile
    /// </summary>
    /// <param name="tzMinutes"></param>
    public class TimeZoneSource(int tzMinutes)
    {
        public string Name { get; } = Format(tzMinutes);
        public string NameShort { get; } = FormatShort(tzMinutes);
        public int TzMinutes { get; } = tzMinutes;

        public static string Format(int tzMinutes)
        {
            int h = Math.Abs(tzMinutes) / 60;
            int m = Math.Abs(tzMinutes) % 60;
            return $"UTC{(tzMinutes < 0 ? "-" : "+")}{h:00}:{m:00}";
        }
        public static string FormatShort(int tzMinutes)
        {
            int h = Math.Abs(tzMinutes) / 60;
            int m = Math.Abs(tzMinutes) % 60;
            return $"{(tzMinutes < 0 ? "-" : "+")}{h:00}:{m:00}";
        }
    }
}
