using BackendChallenge.Api.Exceptions;
using BackendChallenge.Api.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace BackendChallenge.Api.BackgroundJobs;

public class DailySummaryBackgroundJob : BackgroundService
{
    private readonly DailySummaryJobOptions _options;
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<DailySummaryBackgroundJob> _logger;

    public DailySummaryBackgroundJob(
        IServiceScopeFactory serviceScopeFactory,
        ILogger<DailySummaryBackgroundJob> logger,
        IOptions<DailySummaryJobOptions> options)
    {
        _serviceScopeFactory = serviceScopeFactory;
        _logger = logger;
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("Daily summary background job is disabled.");
            return;
        }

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

        var timeZone = GetConfiguredTimeZone();
        var nowLocal = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone);
        var summaryDate = DateOnly.FromDateTime(nowLocal.DateTime);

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

    private TimeSpan GetDelayUntilNextRun()
    {
        var runTime = GetConfiguredRunTime();
        var timeZone = GetConfiguredTimeZone();

        var nowUtc = DateTimeOffset.UtcNow;
        var nowLocal = TimeZoneInfo.ConvertTime(nowUtc, timeZone);

        var nextRunLocal = new DateTimeOffset(
            nowLocal.Year,
            nowLocal.Month,
            nowLocal.Day,
            runTime.Hour,
            runTime.Minute,
            0,
            nowLocal.Offset);

        if (nowLocal >= nextRunLocal)
        {
            nextRunLocal = nextRunLocal.AddDays(1);
        }

        return nextRunLocal.ToUniversalTime() - nowUtc;
    }

    private TimeOnly GetConfiguredRunTime()
    {
        if (TimeOnly.TryParse(_options.RunTime, out var runTime))
        {
            return runTime;
        }

        throw new AppException(
            $"Invalid DailySummaryJob RunTime '{_options.RunTime}'. Expected format is HH:mm, for example 16:40.");
    }

    private TimeZoneInfo GetConfiguredTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(_options.TimeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            throw new AppException(
                $"Invalid DailySummaryJob TimeZoneId '{_options.TimeZoneId}'. Use a valid timezone id, for example Asia/Ho_Chi_Minh.");
        }
        catch (InvalidTimeZoneException)
        {
            throw new AppException(
                $"Invalid DailySummaryJob TimeZoneId '{_options.TimeZoneId}'. Timezone data is corrupted or unavailable.");
        }
    }
}
