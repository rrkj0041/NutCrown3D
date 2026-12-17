using System;
using System.Globalization;

namespace NutCrown.Data
{
    /// <summary>Time source abstraction so date-based rules (daily reward, ad caps) are testable.</summary>
    public interface IClock
    {
        DateTime Now { get; }
    }

    public sealed class DeviceClock : IClock
    {
        public DateTime Now => DateTime.Now;
    }

    public sealed class ManualClock : IClock
    {
        public DateTime Now { get; set; }
        public ManualClock(DateTime now) { Now = now; }
        public void Advance(TimeSpan by) => Now = Now + by;
    }

    public static class DateKeys
    {
        public const string Format = "yyyy-MM-dd";

        public static string ToKey(DateTime date) => date.Date.ToString(Format, CultureInfo.InvariantCulture);

        public static bool TryParse(string key, out DateTime date) =>
            DateTime.TryParseExact(key, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

        /// <summary>Time left until the next local midnight, when daily content renews.</summary>
        public static TimeSpan UntilNextDay(DateTime now)
        {
            TimeSpan left = now.Date.AddDays(1) - now;
            return left < TimeSpan.Zero ? TimeSpan.Zero : left;
        }

        /// <summary>Formats a countdown as HH:MM:SS (hours can exceed 24 only if given).</summary>
        public static string FormatCountdown(TimeSpan t)
        {
            if (t < TimeSpan.Zero) t = TimeSpan.Zero;
            int hours = (int)t.TotalHours;
            return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}:{2:00}", hours, t.Minutes, t.Seconds);
        }

        public static long ToUnixSeconds(DateTime t) =>
            (long)(t.ToUniversalTime() - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
    }
}
