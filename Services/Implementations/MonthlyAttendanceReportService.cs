using System.Globalization;
using System.Net;
using System.Text;
using ChurchPortal.Core.Dtos.Reports;
using ChurchPortal.Core.Entities;
using ChurchPortal.DataContext;
using ChurchPortal.Services.Implementations.Reporting;
using ChurchPortal.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ChurchPortal.Services.Implementations
{
    /// <summary>
    /// Builds last month's church attendance report (PDF and/or Excel) and emails it to the
    /// addresses listed in MonthlyReports.json.
    /// </summary>
    public class MonthlyAttendanceReportService : IMonthlyAttendanceReportService
    {
        public const string MarkerEntity = "MonthlyAttendanceReport";
        private const string Organisation = "RCCG Hephzibah Parish";
        // Invariant culture: English month names and 1,234 number grouping, even without ICU on the server.
        private static readonly CultureInfo En = CultureInfo.InvariantCulture;

        private readonly ChurchPortalDbContext _context;
        private readonly IFellowshipManagementService _fellowship;
        private readonly IEmailSender _email;
        private readonly IOptionsMonitor<MonthlyReportOptions> _options;
        private readonly ILogger<MonthlyAttendanceReportService> _logger;

        public MonthlyAttendanceReportService(
            ChurchPortalDbContext context,
            IFellowshipManagementService fellowship,
            IEmailSender email,
            IOptionsMonitor<MonthlyReportOptions> options,
            ILogger<MonthlyAttendanceReportService> logger)
        {
            _context = context;
            _fellowship = fellowship;
            _email = email;
            _options = options;
            _logger = logger;
        }

        // ------------------------------------------------------------------ data

        private sealed class ServiceRow
        {
            public DateTime Date { get; set; }
            public string Day { get; set; } = string.Empty;
            public ServiceType Type { get; set; }
            public string? Preacher { get; set; }
            public string? Theme { get; set; }
            public bool Recorded { get; set; }
            public bool Approved { get; set; }
            public int Men { get; set; }
            public int Women { get; set; }
            public int Children { get; set; }
            public int SundaySchool { get; set; }
            public int Online { get; set; }
            public int FirstTimers { get; set; }
            public int NewConverts { get; set; }
            public int Total { get; set; }
        }

        private sealed class TypeRow
        {
            public string Label { get; set; } = string.Empty;
            public int Services { get; set; }
            public int Men { get; set; }
            public int Women { get; set; }
            public int Children { get; set; }
            public int SundaySchool { get; set; }
            public int Online { get; set; }
            public int FirstTimers { get; set; }
            public int NewConverts { get; set; }
            public int Total { get; set; }
            public double Average => Services == 0 ? 0 : (double)Total / Services;
        }

        private sealed class MonthData
        {
            public int Year { get; set; }
            public int Month { get; set; }
            public string MonthName { get; set; } = string.Empty;
            public DateTime GeneratedAt { get; set; }
            public List<ServiceRow> Services { get; set; } = new();
            public List<TypeRow> ByType { get; set; } = new();
            public int ServicesHeld => Services.Count;
            public int ServicesRecorded => Services.Count(s => s.Recorded);
            public int Total => Services.Sum(s => s.Total);
            public int FirstTimers => Services.Sum(s => s.FirstTimers);
            public int NewConverts => Services.Sum(s => s.NewConverts);
            public int Online => Services.Sum(s => s.Online);
            public double Average => ServicesRecorded == 0 ? 0 : (double)Total / ServicesRecorded;
            public string PreviousMonthName { get; set; } = string.Empty;
            public int PreviousTotal { get; set; }
            public double PreviousAverage { get; set; }
            public FellowshipReportDto? Fellowship { get; set; }
        }

        public static string TypeLabel(ServiceType type) => type switch
        {
            ServiceType.SundayService => "Sunday Service",
            ServiceType.WednesdayBibleStudy => "Wednesday Bible Study",
            ServiceType.Rodah => "Rodah",
            ServiceType.Special => "Special Service",
            _ => type.ToString()
        };

        private async Task<List<ServiceRow>> LoadServicesAsync(int year, int month)
        {
            // Dates are stored as UTC timestamps; take a day either side and keep the calendar month.
            var start = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
            var from = start.AddDays(-1);
            var to = start.AddMonths(1).AddDays(1);

            var services = await _context.Services
                .AsNoTracking()
                .Where(s => !s.IsDeleted && s.Date >= from && s.Date < to)
                .Select(s => new
                {
                    s.Id,
                    s.Date,
                    s.Day,
                    s.ServiceType,
                    s.Preacher,
                    s.Theme
                })
                .ToListAsync();

            services = services.Where(s => s.Date.Year == year && s.Date.Month == month).ToList();
            var ids = services.Select(s => s.Id).ToList();

            var attendance = await _context.Attendances
                .AsNoTracking()
                .Where(a => !a.IsDeleted && ids.Contains(a.ServiceId))
                .Select(a => new
                {
                    a.ServiceId,
                    a.Men,
                    a.Women,
                    a.Children,
                    a.SundaySchool,
                    a.OnlineAttendance,
                    a.FirstTimers,
                    a.NewConverts,
                    a.Total,
                    a.IsApproved
                })
                .ToListAsync();

            var byService = attendance.GroupBy(a => a.ServiceId).ToDictionary(g => g.Key, g => g.ToList());
            return services
                .OrderBy(s => s.Date)
                .Select(s =>
                {
                    byService.TryGetValue(s.Id, out var records);
                    records ??= new();
                    return new ServiceRow
                    {
                        Date = s.Date,
                        Day = string.IsNullOrWhiteSpace(s.Day) ? s.Date.ToString("dddd", En) : s.Day,
                        Type = s.ServiceType,
                        Preacher = s.Preacher,
                        Theme = s.Theme,
                        Recorded = records.Count > 0,
                        Approved = records.Count > 0 && records.All(r => r.IsApproved),
                        Men = records.Sum(r => r.Men),
                        Women = records.Sum(r => r.Women),
                        Children = records.Sum(r => r.Children),
                        SundaySchool = records.Sum(r => r.SundaySchool),
                        Online = records.Sum(r => r.OnlineAttendance),
                        FirstTimers = records.Sum(r => r.FirstTimers),
                        NewConverts = records.Sum(r => r.NewConverts),
                        Total = records.Sum(r => r.Total)
                    };
                })
                .ToList();
        }

        private async Task<MonthData> LoadAsync(int year, int month)
        {
            if (month < 1 || month > 12 || year < 2000 || year > 2100)
            {
                throw new ArgumentException("Choose a month between 1 and 12 and a sensible year.");
            }

            var data = new MonthData
            {
                Year = year,
                Month = month,
                MonthName = new DateTime(year, month, 1).ToString("MMMM yyyy", En),
                GeneratedAt = ChurchNow(),
                Services = await LoadServicesAsync(year, month)
            };

            data.ByType = data.Services
                .GroupBy(s => s.Type)
                .OrderBy(g => g.Key)
                .Select(g => new TypeRow
                {
                    Label = TypeLabel(g.Key),
                    Services = g.Count(s => s.Recorded),
                    Men = g.Sum(s => s.Men),
                    Women = g.Sum(s => s.Women),
                    Children = g.Sum(s => s.Children),
                    SundaySchool = g.Sum(s => s.SundaySchool),
                    Online = g.Sum(s => s.Online),
                    FirstTimers = g.Sum(s => s.FirstTimers),
                    NewConverts = g.Sum(s => s.NewConverts),
                    Total = g.Sum(s => s.Total)
                })
                .ToList();

            var previous = new DateTime(year, month, 1).AddMonths(-1);
            var previousServices = await LoadServicesAsync(previous.Year, previous.Month);
            var previousRecorded = previousServices.Count(s => s.Recorded);
            data.PreviousMonthName = previous.ToString("MMMM yyyy", En);
            data.PreviousTotal = previousServices.Sum(s => s.Total);
            data.PreviousAverage = previousRecorded == 0 ? 0 : (double)data.PreviousTotal / previousRecorded;

            if (_options.CurrentValue.IncludeHouseFellowship)
            {
                try
                {
                    var first = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
                    var result = await _fellowship.GetReportAsync(new FellowshipReportQuery
                    {
                        From = first,
                        To = first.AddMonths(1).AddDays(-1)
                    });
                    data.Fellowship = result.Status ? result.Data : null;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "The House Fellowship part of the monthly report could not be built; it is left out.");
                }
            }

            return data;
        }

        // ------------------------------------------------------------------ formatting

        private static string Num(int value) => value.ToString("N0", En);
        private static string Num(double value) => value.ToString("N1", En);

        private static string Change(double current, double previous)
        {
            if (previous <= 0)
            {
                return current > 0 ? "new this month" : "no change";
            }

            var pct = (current - previous) / previous * 100;
            return pct switch
            {
                > 0.05 => $"up {pct:0.#}%",
                < -0.05 => $"down {Math.Abs(pct):0.#}%",
                _ => "no change"
            };
        }

        private static string Status(ServiceRow s) => !s.Recorded ? "Not recorded" : s.Approved ? "Approved" : "Pending";

        private static string FileStem(MonthData d) => $"Attendance-Report-{d.Year:0000}-{d.Month:00}";

        // ------------------------------------------------------------------ PDF

        public async Task<MonthlyReportFile> BuildPdfAsync(int year, int month)
        {
            var data = await LoadAsync(year, month);
            return new MonthlyReportFile
            {
                FileName = FileStem(data) + ".pdf",
                ContentType = "application/pdf",
                Content = RenderPdf(data)
            };
        }

        private static byte[] RenderPdf(MonthData d)
        {
            var pdf = new SimplePdf(
                Organisation,
                "Monthly Attendance Report",
                d.MonthName,
                new[]
                {
                    $"Period: 1 - {DateTime.DaysInMonth(d.Year, d.Month)} {d.MonthName}",
                    $"Generated {d.GeneratedAt.ToString("d MMM yyyy, h:mm tt", En)} (Winnipeg time)"
                },
                $"{Organisation} - Attendance report for {d.MonthName}");

            pdf.Heading("Summary");
            pdf.Stats(new List<(string, string, string?)>
            {
                ("Services held", Num(d.ServicesHeld), d.ServicesRecorded < d.ServicesHeld ? $"{d.ServicesHeld - d.ServicesRecorded} without attendance" : "all recorded"),
                ("Total attendance", Num(d.Total), $"{Change(d.Total, d.PreviousTotal)} vs {d.PreviousMonthName}"),
                ("Average per service", Num(d.Average), $"{Change(d.Average, d.PreviousAverage)} vs {d.PreviousMonthName}"),
                ("First timers", Num(d.FirstTimers), null),
                ("New converts", Num(d.NewConverts), null),
                ("Online", Num(d.Online), null),
                ("Men / Women", $"{Num(d.Services.Sum(s => s.Men))} / {Num(d.Services.Sum(s => s.Women))}", null),
                ("Children", Num(d.Services.Sum(s => s.Children)), null)
            });

            if (d.Services.Count == 0)
            {
                pdf.Paragraph("No services were recorded for this month.", muted: true);
            }
            else
            {
                pdf.Bars(
                    "Attendance by service",
                    d.Services.Select(s => s.Date.ToString("d MMM", En)).ToList(),
                    d.Services.Select(s => (double)s.Total).ToList());

                var typeRows = d.ByType
                    .Select(t => new[]
                    {
                        t.Label, Num(t.Services), Num(t.Men), Num(t.Women), Num(t.Children), Num(t.Online),
                        Num(t.FirstTimers), Num(t.NewConverts), Num(t.Total), Num(t.Average)
                    })
                    .ToList();
                typeRows.Add(new[]
                {
                    "Total", Num(d.ServicesRecorded), Num(d.ByType.Sum(t => t.Men)), Num(d.ByType.Sum(t => t.Women)),
                    Num(d.ByType.Sum(t => t.Children)), Num(d.Online), Num(d.FirstTimers), Num(d.NewConverts), Num(d.Total), Num(d.Average)
                });
                pdf.Table(
                    "By service type",
                    new[] { "Service type", "Services", "Men", "Women", "Children", "Online", "First timers", "New conv.", "Total", "Average" },
                    new double[] { 2.6, 1, 0.9, 0.9, 1, 0.9, 1.1, 1, 1, 1 },
                    new[] { false, true, true, true, true, true, true, true, true, true },
                    typeRows,
                    totalRow: true);

                pdf.Heading("Every service");
                var serviceRows = d.Services
                    .Select(s => new[]
                    {
                        s.Date.ToString("ddd d MMM", En), TypeLabel(s.Type), s.Preacher ?? string.Empty,
                        Num(s.Men), Num(s.Women), Num(s.Children), Num(s.Online), Num(s.FirstTimers), Num(s.NewConverts), Num(s.Total), Status(s)
                    })
                    .ToList();
                serviceRows.Add(new[]
                {
                    "Total", $"{d.ServicesHeld} services", string.Empty,
                    Num(d.Services.Sum(s => s.Men)), Num(d.Services.Sum(s => s.Women)), Num(d.Services.Sum(s => s.Children)),
                    Num(d.Online), Num(d.FirstTimers), Num(d.NewConverts), Num(d.Total), string.Empty
                });
                pdf.Table(
                    null,
                    new[] { "Date", "Service", "Preacher", "Men", "Women", "Child.", "Online", "1st time", "Conv.", "Total", "Status" },
                    new double[] { 1.3, 1.9, 1.9, 0.75, 0.8, 0.75, 0.8, 0.85, 0.7, 0.8, 1.15 },
                    new[] { false, false, false, true, true, true, true, true, true, true, false },
                    serviceRows,
                    totalRow: true);
            }

            if (d.Fellowship != null)
            {
                var f = d.Fellowship;
                var totals = f.Summary;
                pdf.Heading("House Fellowship");
                pdf.Stats(new List<(string, string, string?)>
                {
                    ("Active centres", Num(totals.TotalCenters), $"{totals.AssignedCenters} with an officer"),
                    ("Submissions", $"{totals.ReceivedSubmissions} / {totals.ExpectedSubmissions}", $"{totals.SubmissionRate:0.#}% received"),
                    ("Total attendance", Num(totals.TotalAttendance), $"{Num(totals.AveragePerMeeting)} per meeting"),
                    ("New converts", Num(totals.NewConverts), null)
                });

                var centreRows = f.Centers
                    .Where(c => !c.IsArchived || c.Records > 0)
                    .Select(c => new[]
                    {
                        c.CenterName, c.OfficerName ?? "Not linked", Num(c.Records), Num(c.Men), Num(c.Women), Num(c.Children),
                        Num(c.NewConverts), Num(c.TotalAttendance), Num(c.AveragePerMeeting), $"{c.WeeksSubmitted}/{c.WeeksExpected}"
                    })
                    .ToList();
                pdf.Table(
                    "Centres",
                    new[] { "Centre", "Officer", "Meetings", "Men", "Women", "Child.", "Conv.", "Total", "Average", "Weeks" },
                    new double[] { 2.4, 1.9, 0.9, 0.7, 0.8, 0.7, 0.7, 0.8, 0.9, 0.8 },
                    new[] { false, false, true, true, true, true, true, true, true, true },
                    centreRows,
                    emptyText: "No House Fellowship centres.");
            }

            return pdf.Build();
        }

        // ------------------------------------------------------------------ Excel

        public async Task<MonthlyReportFile> BuildXlsxAsync(int year, int month)
        {
            var data = await LoadAsync(year, month);
            return new MonthlyReportFile
            {
                FileName = FileStem(data) + ".xlsx",
                ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                Content = RenderXlsx(data)
            };
        }

        private static byte[] RenderXlsx(MonthData d)
        {
            var sheets = new List<XlsxSheet>();

            // Summary
            var summary = new XlsxSheet("Summary")
            {
                Widths = new double[] { 30, 18, 34 },
                Formats = new[] { XlsxFormat.Text, XlsxFormat.Text, XlsxFormat.Text }
            };
            summary.Title($"{Organisation} - Monthly Attendance Report", 3)
                .Subtitle($"{d.MonthName} - generated {d.GeneratedAt.ToString("d MMM yyyy, h:mm tt", En)} (Winnipeg time)", 3)
                .Add(XlsxRowStyle.Normal);
            summary.Add(XlsxRowStyle.Header, "Measure", "Value", $"Compared with {d.PreviousMonthName}")
                .Add(XlsxRowStyle.Normal, "Services held", d.ServicesHeld, d.ServicesRecorded < d.ServicesHeld ? $"{d.ServicesHeld - d.ServicesRecorded} without attendance" : "all recorded")
                .Add(XlsxRowStyle.Normal, "Total attendance", d.Total, $"{Change(d.Total, d.PreviousTotal)} (was {Num(d.PreviousTotal)})")
                .Add(XlsxRowStyle.Normal, "Average per service", Math.Round(d.Average, 1), $"{Change(d.Average, d.PreviousAverage)} (was {Num(d.PreviousAverage)})")
                .Add(XlsxRowStyle.Normal, "Men", d.Services.Sum(s => s.Men), null)
                .Add(XlsxRowStyle.Normal, "Women", d.Services.Sum(s => s.Women), null)
                .Add(XlsxRowStyle.Normal, "Children", d.Services.Sum(s => s.Children), null)
                .Add(XlsxRowStyle.Normal, "Sunday school", d.Services.Sum(s => s.SundaySchool), null)
                .Add(XlsxRowStyle.Normal, "Online", d.Online, null)
                .Add(XlsxRowStyle.Normal, "First timers", d.FirstTimers, null)
                .Add(XlsxRowStyle.Normal, "New converts", d.NewConverts, null);
            sheets.Add(summary);

            // Every service
            var services = new XlsxSheet("Services")
            {
                Widths = new double[] { 14, 12, 24, 24, 30, 9, 9, 10, 13, 9, 12, 13, 10, 14 },
                Formats = new[]
                {
                    XlsxFormat.Date, XlsxFormat.Text, XlsxFormat.Text, XlsxFormat.Text, XlsxFormat.Text,
                    XlsxFormat.Int, XlsxFormat.Int, XlsxFormat.Int, XlsxFormat.Int, XlsxFormat.Int, XlsxFormat.Int,
                    XlsxFormat.Int, XlsxFormat.Int, XlsxFormat.Text
                }
            };
            services.Title($"Services - {d.MonthName}", 14).Add(XlsxRowStyle.Normal);
            services.HeaderRow = services.NextRow;
            services.Add(XlsxRowStyle.Header, "Date", "Day", "Service", "Preacher", "Theme", "Men", "Women", "Children",
                "Sunday school", "Online", "First timers", "New converts", "Total", "Status");
            var firstData = services.NextRow;
            foreach (var s in d.Services)
            {
                services.Add(XlsxRowStyle.Normal, s.Date, s.Day, TypeLabel(s.Type), s.Preacher, s.Theme,
                    s.Men, s.Women, s.Children, s.SundaySchool, s.Online, s.FirstTimers, s.NewConverts, s.Total, Status(s));
            }

            var lastData = services.NextRow - 1;
            services.FilterLastRow = Math.Max(services.HeaderRow, lastData);
            XlsxFormula SumCell(int col, int value) => d.Services.Count == 0
                ? new XlsxFormula("0", 0)
                : new XlsxFormula($"SUM({SimpleXlsx.ColumnName(col)}{firstData}:{SimpleXlsx.ColumnName(col)}{lastData})", value);
            services.Add(XlsxRowStyle.Total, "Total", null, $"{d.ServicesHeld} services", null, null,
                SumCell(5, d.Services.Sum(s => s.Men)), SumCell(6, d.Services.Sum(s => s.Women)), SumCell(7, d.Services.Sum(s => s.Children)),
                SumCell(8, d.Services.Sum(s => s.SundaySchool)), SumCell(9, d.Online), SumCell(10, d.FirstTimers), SumCell(11, d.NewConverts),
                SumCell(12, d.Total), null);
            sheets.Add(services);

            // By type
            var byType = new XlsxSheet("By Service Type")
            {
                Widths = new double[] { 26, 10, 9, 9, 10, 13, 9, 12, 13, 10, 12 },
                Formats = new[]
                {
                    XlsxFormat.Text, XlsxFormat.Int, XlsxFormat.Int, XlsxFormat.Int, XlsxFormat.Int, XlsxFormat.Int,
                    XlsxFormat.Int, XlsxFormat.Int, XlsxFormat.Int, XlsxFormat.Int, XlsxFormat.Decimal
                }
            };
            byType.Title($"By service type - {d.MonthName}", 11).Add(XlsxRowStyle.Normal);
            byType.HeaderRow = byType.NextRow;
            byType.Add(XlsxRowStyle.Header, "Service type", "Services", "Men", "Women", "Children", "Sunday school", "Online",
                "First timers", "New converts", "Total", "Average");
            foreach (var t in d.ByType)
            {
                byType.Add(XlsxRowStyle.Normal, t.Label, t.Services, t.Men, t.Women, t.Children, t.SundaySchool, t.Online,
                    t.FirstTimers, t.NewConverts, t.Total, Math.Round(t.Average, 1));
            }

            byType.FilterLastRow = byType.NextRow - 1;
            byType.Add(XlsxRowStyle.Total, "Total", d.ServicesRecorded, d.ByType.Sum(t => t.Men), d.ByType.Sum(t => t.Women),
                d.ByType.Sum(t => t.Children), d.ByType.Sum(t => t.SundaySchool), d.Online, d.FirstTimers, d.NewConverts, d.Total,
                Math.Round(d.Average, 1));
            sheets.Add(byType);

            // House Fellowship
            if (d.Fellowship != null)
            {
                var f = d.Fellowship;
                var hf = new XlsxSheet("House Fellowship")
                {
                    Widths = new double[] { 30, 18, 24, 10, 9, 9, 10, 12, 10, 10, 12, 14 },
                    Formats = new[]
                    {
                        XlsxFormat.Text, XlsxFormat.Text, XlsxFormat.Text, XlsxFormat.Int, XlsxFormat.Int, XlsxFormat.Int,
                        XlsxFormat.Int, XlsxFormat.Int, XlsxFormat.Int, XlsxFormat.Decimal, XlsxFormat.Text, XlsxFormat.Text
                    }
                };
                hf.Title($"House Fellowship - {d.MonthName}", 12)
                    .Subtitle($"{f.Summary.TotalCenters} centres, {f.Summary.ReceivedSubmissions} of {f.Summary.ExpectedSubmissions} weekly submissions received ({f.Summary.SubmissionRate:0.#}%), {Num(f.Summary.TotalAttendance)} total attendance, {Num(f.Summary.NewConverts)} new converts", 12)
                    .Add(XlsxRowStyle.Normal);
                hf.HeaderRow = hf.NextRow;
                hf.Add(XlsxRowStyle.Header, "Centre", "Area", "Officer", "Meetings", "Men", "Women", "Children", "New converts",
                    "Total", "Average", "Weeks", "Status");
                foreach (var c in f.Centers.Where(c => !c.IsArchived || c.Records > 0))
                {
                    hf.Add(XlsxRowStyle.Normal, c.CenterName, c.Area, c.OfficerName ?? "Not linked", c.Records, c.Men, c.Women,
                        c.Children, c.NewConverts, c.TotalAttendance, Math.Round(c.AveragePerMeeting, 1),
                        $"{c.WeeksSubmitted}/{c.WeeksExpected}", c.SubmissionStatus);
                }

                hf.FilterLastRow = hf.NextRow - 1;
                hf.Add(XlsxRowStyle.Total, "Total", null, null, f.Summary.Records, f.Summary.Men, f.Summary.Women,
                    f.Summary.Children, f.Summary.NewConverts, f.Summary.TotalAttendance, Math.Round(f.Summary.AveragePerMeeting, 1),
                    $"{f.Summary.ReceivedSubmissions}/{f.Summary.ExpectedSubmissions}", null);
                sheets.Add(hf);
            }

            return SimpleXlsx.Build(sheets, $"Monthly Attendance Report - {d.MonthName}", Organisation);
        }

        // ------------------------------------------------------------------ email

        private static string MarkerAction(int year, int month) => $"Sent {year:0000}-{month:00}";

        public Task<bool> WasSentAsync(int year, int month)
        {
            var action = MarkerAction(year, month);
            return _context.AuditLogs.AnyAsync(a => a.EntityName == MarkerEntity && a.Action == action && !a.IsDeleted);
        }

        public async Task<MonthlyReportSendResult> SendAsync(int year, int month, bool force, Guid? requestedByUserId = null)
        {
            var options = _options.CurrentValue;
            var result = new MonthlyReportSendResult { Year = year, Month = month };
            var recipients = options.CleanRecipients();

            if (recipients.Count == 0)
            {
                result.Message = "No recipients are listed in MonthlyReports.json, so nothing was sent.";
                return result;
            }

            if (!_email.IsConfigured)
            {
                result.Message = "Email delivery is not configured on the server (RESEND_API_KEY is missing).";
                return result;
            }

            if (!force && await WasSentAsync(year, month))
            {
                result.AlreadySent = true;
                result.Message = "This month's report was already emailed. Use force=true to send it again.";
                return result;
            }

            var data = await LoadAsync(year, month);
            var attachments = new List<EmailAttachment>();
            if (options.WantsPdf)
            {
                attachments.Add(new EmailAttachment(FileStem(data) + ".pdf", RenderPdf(data), "application/pdf"));
            }

            if (options.WantsXlsx)
            {
                attachments.Add(new EmailAttachment(FileStem(data) + ".xlsx", RenderXlsx(data),
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"));
            }

            var prefix = string.IsNullOrWhiteSpace(options.SubjectPrefix) ? string.Empty : options.SubjectPrefix!.Trim() + " - ";
            var subject = $"{prefix}Attendance report for {data.MonthName}";
            var body = EmailBody(data, attachments);

            foreach (var to in recipients)
            {
                try
                {
                    await _email.SendAsync(to, subject, body, attachments);
                    result.SentTo.Add(to);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "The {Month} attendance report could not be emailed to {To}.", data.MonthName, to);
                    result.Failed.Add(to);
                }
            }

            result.Sent = result.SentTo.Count > 0;
            if (result.Sent)
            {
                _context.AuditLogs.Add(new AuditLog
                {
                    EntityName = MarkerEntity,
                    EntityId = Guid.Empty,
                    Action = MarkerAction(year, month),
                    UserId = requestedByUserId ?? Guid.Empty,
                    Details = $"{data.MonthName} attendance report emailed to {string.Join(", ", result.SentTo)}" +
                              (result.Failed.Count > 0 ? $"; failed for {string.Join(", ", result.Failed)}" : string.Empty) + "."
                });
                await _context.SaveChangesAsync();
            }

            result.Message = result.Failed.Count == 0
                ? $"The {data.MonthName} report was emailed to {result.SentTo.Count} recipient(s)."
                : $"Sent to {result.SentTo.Count}, failed for {result.Failed.Count}: {string.Join(", ", result.Failed)}.";
            _logger.LogInformation("Monthly attendance report: {Message}", result.Message);
            return result;
        }

        private static string EmailBody(MonthData d, IReadOnlyList<EmailAttachment> attachments)
        {
            static string E(string s) => WebUtility.HtmlEncode(s);
            var rows = new StringBuilder();
            void Row(string label, string value) =>
                rows.Append("<tr><td style=\"padding:6px 12px;border-bottom:1px solid #e5e7eb;color:#4b5563\">")
                    .Append(E(label)).Append("</td><td style=\"padding:6px 12px;border-bottom:1px solid #e5e7eb;text-align:right;font-weight:600\">")
                    .Append(E(value)).Append("</td></tr>");

            Row("Services held", Num(d.ServicesHeld));
            Row("Total attendance", $"{Num(d.Total)} ({Change(d.Total, d.PreviousTotal)})");
            Row("Average per service", $"{Num(d.Average)} ({Change(d.Average, d.PreviousAverage)})");
            Row("First timers", Num(d.FirstTimers));
            Row("New converts", Num(d.NewConverts));
            Row("Online", Num(d.Online));
            foreach (var t in d.ByType)
            {
                Row($"{t.Label} (average)", $"{Num(t.Average)} over {t.Services}");
            }

            if (d.Fellowship != null)
            {
                Row("House Fellowship attendance", Num(d.Fellowship.Summary.TotalAttendance));
                Row("House Fellowship submissions", $"{d.Fellowship.Summary.ReceivedSubmissions} of {d.Fellowship.Summary.ExpectedSubmissions}");
            }

            var files = attachments.Count == 0
                ? "No files are attached."
                : "Attached: " + string.Join(" and ", attachments.Select(a => E(a.FileName))) + ".";

            return
                "<div style=\"font-family:Segoe UI,Arial,sans-serif;max-width:560px;color:#111827\">" +
                $"<h2 style=\"margin:0 0 4px;color:#1f3864\">Attendance report - {E(d.MonthName)}</h2>" +
                $"<p style=\"margin:0 0 16px;color:#6b7280\">{E(Organisation)}. Compared with {E(d.PreviousMonthName)}.</p>" +
                $"<table style=\"border-collapse:collapse;width:100%;font-size:14px\">{rows}</table>" +
                $"<p style=\"margin:16px 0 0\">{files}</p>" +
                "<p style=\"margin:16px 0 0;font-size:12px;color:#9ca3af\">This email is sent automatically each month by the church portal. " +
                "To change who receives it, edit MonthlyReports.json in the backend.</p>" +
                "</div>";
        }

        // ------------------------------------------------------------------ time

        public static TimeZoneInfo Zone(string? id)
        {
            foreach (var candidate in new[] { id, "America/Winnipeg", "Central Standard Time" })
            {
                if (string.IsNullOrWhiteSpace(candidate))
                {
                    continue;
                }

                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById(candidate!);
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

        private DateTime ChurchNow() => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zone(_options.CurrentValue.TimeZone));
    }
}
