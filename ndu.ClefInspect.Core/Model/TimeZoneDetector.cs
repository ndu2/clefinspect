using System.Text.RegularExpressions;

namespace ndu.ClefInspect.Model
{
    /// <summary>
    /// tries to recontsruct the timezone given an event with some sort of local timestamp in the message
    /// </summary>
    public class TimeZoneDetector
    {
        private static Regex DateStringReg = new(@"(\d{1,4})[./-](\d{1,4})[./-](\d{1,4})\D*(\d{1,2}):(\d{2})(?::\d{2})?\s?([AP]M)?");
        public TimeZoneSource? DetermineTzMinutes(ClefLine line)
        {
            return DetermineTzMinutes(line.Time?.ToUniversalTime(), line.Message);
        }
        public TimeZoneSource? DetermineTzMinutes(DateTime? evt, string? dt)
        {
            if(evt == null || dt == null)
            {
                return null;
            }
            int? offset = null;
            Match x = DateStringReg.Match(dt);
            if (x.Success)
            {
                int d1 = int.Parse(x.Groups[1].Value);
                int d2 = int.Parse(x.Groups[2].Value);
                int d3 = int.Parse(x.Groups[3].Value);
                int h = int.Parse(x.Groups[4].Value);
                int m = int.Parse(x.Groups[5].Value);
                if (x.Groups[6].Success)
                {
                    if(x.Groups[6].Value == "PM" && h < 12)
                    {
                        h += 12;
                    }
                    if (x.Groups[6].Value == "AM" && h == 12)
                    {
                        h -= 12;
                    }
                }
                // try all possible date interpretations and use the first one from with a tz offset is reasonable
                int? ymd = CalcOffset(tRef: evt.Value, year: d1, month: d2, day: d3, hour: h, minute: m);
                int? dmy = CalcOffset(tRef: evt.Value, year: d3, month: d2, day: d1, hour: h, minute: m);
                int? mdy = CalcOffset(tRef: evt.Value, year: d3, month: d1, day: d2, hour: h, minute: m);
                offset = ymd ?? dmy ?? mdy;
            }
            return offset.HasValue ? new TimeZoneSource(offset.Value) : null;
        }

        private int? CalcOffset(DateTime tRef, int year, int month, int day, int hour, int minute)
        {
            try
            {
                if(year < 100)
                {
                    year += 2000;
                }
                DateTime loc = new(year: year, month: month, day: day, hour: hour, minute: minute, second: 0);
                TimeSpan offset = loc - tRef;
                // date string in dt and evt may be racy, by a couple of seconds. and time zones
                // can be not stranger than +5:45,, +12:45, etc. (not +12:46) -> round to 5min and
                // when we are off by 1min, assumeing to be comparable
                int offsMinutes = (int)offset.TotalMinutes;
                int offsMinutes5min = (int)(Math.Round(offset.TotalHours * 12.0, 0) / 12.0 * 60.0);
                // only accept offsets of real time zones
                if (Math.Abs(offsMinutes5min - offsMinutes) <= 1 &&
                    TimeZones.UtcOffsetLookup.ContainsKey(TimeZoneSource.Format(offsMinutes5min)))
                {
                    return offsMinutes5min;
                }
                // probably some other date string than a local reference date. ignore
                return null;
            }
            catch(Exception)
            {
                // invalid date or time interpretation, ignore
                return null;
            }
        }
    }
}
