using ChurchPortal.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ChurchPortal.Services.Implementations
{
    /// <summary>
    /// Emails last month's attendance report once a month. It checks every hour; once the day and
    /// hour in MonthlyReports.json have passed and last month has not been emailed yet, it sends it.
    /// If the server was asleep at that moment (Render's free plan sleeps when idle), the report goes
    /// out the next time the server is awake. Only the most recent finished month is ever sent.
    /// </summary>
    public class MonthlyReportWorker : BackgroundService
    {
        private static readonly TimeSpan CheckEvery = TimeSpan.FromHours(1);
        private static readonly TimeSpan FirstCheckAfter = TimeSpan.FromMinutes(2);

        private readonly IServiceScopeFactory _scopes;
        private readonly IOptionsMonitor<MonthlyReportOptions> _options;
        private readonly ILogger<MonthlyReportWorker> _logger;

        public MonthlyReportWorker(IServiceScopeFactory scopes, IOptionsMonitor<MonthlyReportOptions> options, ILogger<MonthlyReportWorker> logger)
        {
            _scopes = scopes;
            _options = options;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                // Let the app finish starting (migrations, seeders) before the first check.
                await Task.Delay(FirstCheckAfter, stoppingToken);
            }
            catch (TaskCanceledException)
            {
                return;
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await CheckAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "The monthly attendance report check failed; it will try again in an hour.");
                }

                try
                {
                    await Task.Delay(CheckEvery, stoppingToken);
                }
                catch (TaskCanceledException)
                {
                    return;
                }
            }
        }

        private async Task CheckAsync()
        {
            var options = _options.CurrentValue;
            if (!options.Enabled)
            {
                return;
            }

            if (options.CleanRecipients().Count == 0)
            {
                _logger.LogInformation("Monthly attendance report: no recipients in MonthlyReports.json, nothing to send.");
                return;
            }

            var zone = MonthlyAttendanceReportService.Zone(options.TimeZone);
            var now = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone);
            var sendDay = Math.Clamp(options.SendOnDay, 1, 28);
            var sendHour = Math.Clamp(options.SendAtHour, 0, 23);
            var dueFrom = new DateTime(now.Year, now.Month, sendDay, sendHour, 0, 0);
            if (now < dueFrom)
            {
                return;
            }

            var lastMonth = new DateTime(now.Year, now.Month, 1).AddMonths(-1);

            using var scope = _scopes.CreateScope();
            var reports = scope.ServiceProvider.GetRequiredService<IMonthlyAttendanceReportService>();
            if (await reports.WasSentAsync(lastMonth.Year, lastMonth.Month))
            {
                return;
            }

            var result = await reports.SendAsync(lastMonth.Year, lastMonth.Month, force: false);
            _logger.LogInformation("Monthly attendance report for {Year}-{Month:00}: {Message}", lastMonth.Year, lastMonth.Month, result.Message);
        }
    }
}
