using System;

namespace LongTimer.Core.Tests
{
    internal static class TestTimeZones
    {
        public static TimeZoneInfo Berlin()
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");
            }
            catch (TimeZoneNotFoundException)
            {
                return TimeZoneInfo.FindSystemTimeZoneById("W. Europe Standard Time");
            }
        }
    }
}
