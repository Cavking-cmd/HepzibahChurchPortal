namespace ChurchPortal.Services.Interfaces
{
    /// <summary>
    /// Settings for the monthly attendance report email. They are read from MonthlyReports.json
    /// in the project root (edit that file to change who receives the report). Environment
    /// variables override the file, for example MonthlyReports__Recipients__0=someone@example.com.
    /// </summary>
    public class MonthlyReportOptions
    {
        /// <summary>Turns the automatic monthly email on or off.</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>Who receives the report. Each address gets its own email.</summary>
        public List<string> Recipients { get; set; } = new();

        /// <summary>"pdf", "xlsx" or "both".</summary>
        public string Attachments { get; set; } = "pdf";

        /// <summary>Day of the month to send last month's report (1-28).</summary>
        public int SendOnDay { get; set; } = 1;

        /// <summary>
        /// Time of day (church time zone) from which the report is sent: a whole hour such as 8, or
        /// hours and minutes such as "08:20". Anything unreadable falls back to 8:00.
        /// </summary>
        public string SendAtHour { get; set; } = "8";

        /// <summary>SendAtHour as a time of day. Accepts 8, "8", "8:20" or "08:20".</summary>
        public TimeSpan SendAtTime()
        {
            var text = SendAtHour?.Trim() ?? string.Empty;
            if (int.TryParse(text, out var hour))
            {
                return new TimeSpan(Math.Clamp(hour, 0, 23), 0, 0);
            }

            var parts = text.Split(':');
            if (parts.Length == 2 &&
                int.TryParse(parts[0], out var h) && h is >= 0 and <= 23 &&
                int.TryParse(parts[1], out var m) && m is >= 0 and <= 59)
            {
                return new TimeSpan(h, m, 0);
            }

            return new TimeSpan(8, 0, 0);
        }

        public string TimeZone { get; set; } = "America/Winnipeg";

        /// <summary>Adds the House Fellowship summary to the report.</summary>
        public bool IncludeHouseFellowship { get; set; } = true;

        /// <summary>Optional subject prefix, e.g. the church name.</summary>
        public string? SubjectPrefix { get; set; }

        public bool WantsPdf => !string.Equals(Attachments?.Trim(), "xlsx", StringComparison.OrdinalIgnoreCase);

        public bool WantsXlsx =>
            string.Equals(Attachments?.Trim(), "xlsx", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(Attachments?.Trim(), "both", StringComparison.OrdinalIgnoreCase);

        /// <summary>The recipients, trimmed, without blanks or repeats.</summary>
        public List<string> CleanRecipients() =>
            (Recipients ?? new List<string>())
                .Select(r => r?.Trim() ?? string.Empty)
                .Where(r => r.Length > 0 && r.Contains('@'))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
    }

    public class MonthlyReportFile
    {
        public required string FileName { get; set; }
        public required string ContentType { get; set; }
        public required byte[] Content { get; set; }
    }

    public class MonthlyReportSendResult
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public bool Sent { get; set; }
        public bool AlreadySent { get; set; }
        public List<string> SentTo { get; set; } = new();
        public List<string> Failed { get; set; } = new();
        public string Message { get; set; } = string.Empty;
    }

    public interface IMonthlyAttendanceReportService
    {
        /// <summary>The report for one month as a PDF.</summary>
        Task<MonthlyReportFile> BuildPdfAsync(int year, int month);

        /// <summary>The report for one month as an Excel workbook (.xlsx).</summary>
        Task<MonthlyReportFile> BuildXlsxAsync(int year, int month);

        /// <summary>
        /// Emails the report for one month to everyone in MonthlyReports.json. Unless forced, a
        /// month that was already emailed is not sent again.
        /// </summary>
        Task<MonthlyReportSendResult> SendAsync(int year, int month, bool force, Guid? requestedByUserId = null);

        /// <summary>True once the report for this month has been emailed.</summary>
        Task<bool> WasSentAsync(int year, int month);
    }
}
