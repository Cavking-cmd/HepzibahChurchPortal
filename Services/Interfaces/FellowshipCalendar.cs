namespace ChurchPortal.Services.Interfaces
{
    /// <summary>
    /// Dates for House Fellowship reporting. Attendance dates are calendar days (stored as midnight UTC).
    /// A reporting week runs Monday to Sunday. "Today" is taken in the church's time zone (Winnipeg),
    /// so a Sunday-evening meeting is not counted as Monday.
    /// </summary>
    public static class FellowshipCalendar
    {
        private static readonly TimeZoneInfo ChurchZone = FindZone();

        private static TimeZoneInfo FindZone()
        {
            foreach (var id in new[] { "America/Winnipeg", "Central Standard Time" })
            {
                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById(id);
                }
                catch (TimeZoneNotFoundException)
                {
                }
                catch (InvalidTimeZoneException)
                {
                }
            }

            return TimeZoneInfo.Utc;
        }

        /// <summary>Today's date in the church's time zone, as midnight UTC.</summary>
        public static DateTime Today()
        {
            var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, ChurchZone);
            return Day(local);
        }

        /// <summary>The calendar day of a value, as midnight UTC.</summary>
        public static DateTime Day(DateTime value) => DateTime.SpecifyKind(value.Date, DateTimeKind.Utc);

        /// <summary>Monday of the week that contains this day.</summary>
        public static DateTime WeekStart(DateTime value)
        {
            var day = Day(value);
            var offset = ((int)day.DayOfWeek + 6) % 7; // Monday = 0 ... Sunday = 6
            return day.AddDays(-offset);
        }

        /// <summary>Sunday of the week that contains this day.</summary>
        public static DateTime WeekEnd(DateTime value) => WeekStart(value).AddDays(6);

        /// <summary>
        /// The reporting period to use. With no dates, the last 12 weeks up to today.
        /// Swapped dates are put in order.
        /// </summary>
        public static (DateTime From, DateTime To) Period(DateTime? from, DateTime? to)
        {
            var today = Today();
            var end = to.HasValue ? Day(to.Value) : today;
            var start = from.HasValue ? Day(from.Value) : WeekStart(end).AddDays(-7 * 11);
            return start <= end ? (start, end) : (end, start);
        }

        /// <summary>
        /// Weeks (Mondays) a centre is expected to submit in: every Monday–Sunday week that overlaps the
        /// period and has already finished (or is the current week and the centre already submitted —
        /// handled by the caller).
        /// </summary>
        public static List<DateTime> CompletedWeeks(DateTime from, DateTime to)
        {
            var today = Today();
            var weeks = new List<DateTime>();
            for (var week = WeekStart(from); week <= to; week = week.AddDays(7))
            {
                if (week.AddDays(6) < today)
                {
                    weeks.Add(week);
                }
            }

            return weeks;
        }

        /// <summary>Every week (Monday) that overlaps the period, finished or not.</summary>
        public static List<DateTime> AllWeeks(DateTime from, DateTime to)
        {
            var weeks = new List<DateTime>();
            for (var week = WeekStart(from); week <= to; week = week.AddDays(7))
            {
                weeks.Add(week);
            }

            return weeks;
        }

        /// <summary>Null when the figures and date are acceptable, otherwise the reason.</summary>
        public static string? CheckAttendance(DateTime date, int men, int women, int children, int newConverts)
        {
            if (men < 0 || women < 0 || children < 0 || newConverts < 0)
            {
                return "Men, women, children and new converts must be whole numbers of 0 or more.";
            }

            if (men > 10000 || women > 10000 || children > 10000 || newConverts > 10000)
            {
                return "One of the numbers is too large. Check the figures and try again.";
            }

            if (date == default)
            {
                return "Choose the date of the fellowship meeting.";
            }

            if (Day(date) > Today())
            {
                return "The meeting date can't be in the future.";
            }

            if (Day(date) < Today().AddYears(-2))
            {
                return "The meeting date is more than two years ago. Check the date.";
            }

            return null;
        }
    }
}
