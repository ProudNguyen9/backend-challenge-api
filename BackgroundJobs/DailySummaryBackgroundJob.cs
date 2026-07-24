using BackendChallenge.Api.Services.Interfaces;

namespace BackendChallenge.Api.BackgroundJobs;

public class DailySummaryBackgroundJob : BackgroundService
{
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<DailySummaryBackgroundJob> _logger;

    public DailySummaryBackgroundJob(
        IServiceScopeFactory serviceScopeFactory,
        ILogger<DailySummaryBackgroundJob> logger)
    {
        _serviceScopeFactory = serviceScopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Daily summary background job started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var delay = GetDelayUntilNextRun();

                _logger.LogInformation(
                    "Daily summary background job will run after {Delay}.",
                    delay);

                await Task.Delay(delay, stoppingToken);

                await RunDailySummaryAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Daily summary background job stopped.");
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Daily summary background job failed.");
            }
        }
    }

    private async Task RunDailySummaryAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceScopeFactory.CreateScope();

        var dailySummaryService = scope.ServiceProvider
            .GetRequiredService<IDailySummaryService>();

        var summaryDate = DateOnly.FromDateTime(DateTime.UtcNow);

        var result = await dailySummaryService.GenerateDailySummaryAsync(
            summaryDate,
            cancellationToken);

        _logger.LogInformation(
            "Daily summary completed. SummaryDate: {SummaryDate}, Status: {Status}, TotalOrders: {TotalOrders}, TotalRevenue: {TotalRevenue}, LowStockProducts: {LowStockProducts}",
            result.SummaryDate,
            result.Status,
            result.TotalOrders,
            result.TotalRevenue,
            result.LowStockProducts);
    }

   private static TimeSpan GetDelayUntilNextRun()
{
    var timeZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
    var nowUtc = DateTimeOffset.UtcNow;
    var nowVietnam = TimeZoneInfo.ConvertTime(nowUtc, timeZone);

    var nextRunVietnam = new DateTimeOffset(
        nowVietnam.Year,
        nowVietnam.Month,
        nowVietnam.Day,
        16,
        40,
        0,
        nowVietnam.Offset);

    if (nowVietnam >= nextRunVietnam)
    {
        nextRunVietnam = nextRunVietnam.AddDays(1);
    }

    return nextRunVietnam.ToUniversalTime() - nowUtc;
}

}
