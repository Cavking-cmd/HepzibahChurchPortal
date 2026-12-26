using System.Security.Claims;
using ChurchPortal.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ChurchPortal.Controllers
{
    /// <summary>
    /// The monthly attendance report. It is emailed automatically (see MonthlyReports.json);
    /// these endpoints let an admin download any month or send it straight away.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class MonthlyReportsController : ControllerBase
    {
        private readonly IMonthlyAttendanceReportService _reports;
        private readonly IOptionsMonitor<MonthlyReportOptions> _options;
        private readonly IEmailSender _email;

        public MonthlyReportsController(IMonthlyAttendanceReportService reports, IOptionsMonitor<MonthlyReportOptions> options, IEmailSender email)
        {
            _reports = reports;
            _options = options;
            _email = email;
        }

        /// <summary>Current settings from MonthlyReports.json (who gets the email, and when).</summary>
        [HttpGet("settings")]
        public IActionResult Settings()
        {
            var o = _options.CurrentValue;
            return Ok(new
            {
                o.Enabled,
                Recipients = o.CleanRecipients(),
                o.Attachments,
                o.SendOnDay,
                o.SendAtHour,
                o.TimeZone,
                o.IncludeHouseFellowship,
                EmailConfigured = _email.IsConfigured
            });
        }

        /// <summary>Downloads the report for a month as a PDF. Defaults to last month.</summary>
        [HttpGet("pdf")]
        public async Task<IActionResult> Pdf([FromQuery] int? year, [FromQuery] int? month)
        {
            var (y, m) = Resolve(year, month);
            try
            {
                var file = await _reports.BuildPdfAsync(y, m);
                return File(file.Content, file.ContentType, file.FileName);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>Downloads the report for a month as an Excel workbook (.xlsx). Defaults to last month.</summary>
        [HttpGet("xlsx")]
        public async Task<IActionResult> Xlsx([FromQuery] int? year, [FromQuery] int? month)
        {
            var (y, m) = Resolve(year, month);
            try
            {
                var file = await _reports.BuildXlsxAsync(y, m);
                return File(file.Content, file.ContentType, file.FileName);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>
        /// Emails the report for a month now. Defaults to last month. A month already emailed is
        /// only sent again with force=true.
        /// </summary>
        [HttpPost("send")]
        public async Task<IActionResult> Send([FromQuery] int? year, [FromQuery] int? month, [FromQuery] bool force = false)
        {
            var (y, m) = Resolve(year, month);
            Guid? userId = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
            try
            {
                var result = await _reports.SendAsync(y, m, force, userId);
                return result.Sent || result.AlreadySent ? Ok(result) : BadRequest(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        private (int Year, int Month) Resolve(int? year, int? month)
        {
            if (year.HasValue && month.HasValue)
            {
                return (year.Value, month.Value);
            }

            var zone = ChurchPortal.Services.Implementations.MonthlyAttendanceReportService.Zone(_options.CurrentValue.TimeZone);
            var now = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone);
            var last = new DateTime(now.Year, now.Month, 1).AddMonths(-1);
            return (year ?? last.Year, month ?? last.Month);
        }
    }
}
