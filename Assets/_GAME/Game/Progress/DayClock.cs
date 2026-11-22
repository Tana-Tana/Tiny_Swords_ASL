using System;
using System.Globalization;

namespace SignQuest.Game
{
    /// <summary>
    /// Play days follow real days: the first launch on a new calendar day is a "new login" (review chests refill,
    /// signs not tried since become due). The very first launch only remembers the date.
    /// </summary>
    public static class DayClock
    {
        public const string DateFormat = "yyyy-MM-dd";

        /// <summary>True when <paramref name="today"/> starts a new play day.</summary>
        public static bool Login(PlayerProgress progress, DateTime today)
        {
            string date = today.ToString(DateFormat, CultureInfo.InvariantCulture);
            if (string.IsNullOrEmpty(progress.LastLoginDate))
            {
                progress.LastLoginDate = date;
                return false;
            }
            if (progress.LastLoginDate == date) return false;
            progress.LastLoginDate = date;
            progress.NewDay();
            return true;
        }
    }
}
