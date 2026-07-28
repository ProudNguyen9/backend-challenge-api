using BackendChallenge.Api.Models.Constants;
using BackendChallenge.Api.Models.Dtos.Jobs;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Repositories.Interfaces;
using BackendChallenge.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Npgsql;
namespace BackendChallenge.Api.Services;

public class DailySummaryService : IDailySummaryService
{
    private readonly IDailySummaryRepository _dailySummaryRepository;
    private readonly IInventoryRepository _inventoryRepository;

    public DailySummaryService(
        IDailySummaryRepository dailySummaryRepository,
        IInventoryRepository inventoryRepository)
    {
        _dailySummaryRepository = dailySummaryRepository;
        _inventoryRepository = inventoryRepository;
    }

    public async Task<DailySummaryJobResult> GenerateDailySummaryAsync(
        DateOnly summaryDate,
        CancellationToken cancellationToken = default)
    {
        var executedAt = DateTimeOffset.UtcNow;

        var existingSummary = await _dailySummaryRepository.GetBySummaryDateAsync(
            summaryDate,
            cancellationToken);

        if (existingSummary is not null)
        {
            return new DailySummaryJobResult
            {
                SummaryDate = existingSummary.SummaryDate,
                TotalOrders = existingSummary.TotalOrders,
                TotalRevenue = existingSummary.TotalRevenue,
                PaidOrders = existingSummary.PaidOrders,
                UnpaidOrders = existingSummary.UnpaidOrders,
                PartiallyPaidOrders = existingSummary.PartiallyPaidOrders,
                LowStockProducts = existingSummary.LowStockProducts,
                ExecutedAt = existingSummary.ExecutedAt,
                Status = DailySummaryStatuses.Skipped,
                ErrorMessage = "Daily summary already exists."
            };
        }

        try
        {
            var salesOrders = await _dailySummaryRepository.GetSalesOrdersByDateAsync(
                summaryDate,
                cancellationToken);

            var (_, lowStockProducts) = await _inventoryRepository.GetLowStockInventoriesAsync(
                page: 1,
                limit: 1,
                cancellationToken);

            var totalOrders = salesOrders.Count;
            var totalRevenue = salesOrders.Sum(order => order.TotalAmount);
            var paidOrders = salesOrders.Count(order => order.PaymentStatus == PaymentStatuses.Paid);
            var unpaidOrders = salesOrders.Count(order => order.PaymentStatus == PaymentStatuses.Unpaid);
            var partiallyPaidOrders = salesOrders.Count(order => order.PaymentStatus == PaymentStatuses.Partial);


            var dailySummary = new DailySummary
            {
                SummaryDate = summaryDate,
                TotalOrders = totalOrders,
                TotalRevenue = totalRevenue,
                PaidOrders = paidOrders,
                UnpaidOrders = unpaidOrders,
                PartiallyPaidOrders = partiallyPaidOrders,
                LowStockProducts = lowStockProducts,
                ExecutedAt = executedAt,
                Status = DailySummaryStatuses.Success
            };

            _dailySummaryRepository.Add(dailySummary);
            await _dailySummaryRepository.SaveChangesAsync(cancellationToken);

            return new DailySummaryJobResult
            {
                SummaryDate = summaryDate,
                TotalOrders = totalOrders,
                TotalRevenue = totalRevenue,
                PaidOrders = paidOrders,
                UnpaidOrders = unpaidOrders,
                PartiallyPaidOrders = partiallyPaidOrders,
                LowStockProducts = lowStockProducts,
                ExecutedAt = executedAt,
                Status = DailySummaryStatuses.Success
            };
        }
        catch (DbUpdateException exception)
    when (exception.InnerException is PostgresException postgresException &&
          postgresException.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            var existingSummaryAfterConflict = await _dailySummaryRepository.GetBySummaryDateAsync(
                summaryDate,
                cancellationToken);

            if (existingSummaryAfterConflict is not null)
            {
                return new DailySummaryJobResult
                {
                    SummaryDate = existingSummaryAfterConflict.SummaryDate,
                    TotalOrders = existingSummaryAfterConflict.TotalOrders,
                    TotalRevenue = existingSummaryAfterConflict.TotalRevenue,
                    PaidOrders = existingSummaryAfterConflict.PaidOrders,
                    UnpaidOrders = existingSummaryAfterConflict.UnpaidOrders,
                    PartiallyPaidOrders = existingSummaryAfterConflict.PartiallyPaidOrders,
                    LowStockProducts = existingSummaryAfterConflict.LowStockProducts,
                    ExecutedAt = existingSummaryAfterConflict.ExecutedAt,
                    Status = DailySummaryStatuses.Skipped,
                    ErrorMessage = "Daily summary already exists due to concurrent execution."
                };
            }

            return new DailySummaryJobResult
            {
                SummaryDate = summaryDate,
                ExecutedAt = executedAt,
                Status = DailySummaryStatuses.Skipped,
                ErrorMessage = "Daily summary already exists due to concurrent execution."
            };
        }
        catch (Exception exception)
        {
            var failedSummary = new DailySummary
            {
                SummaryDate = summaryDate,
                TotalOrders = 0,
                TotalRevenue = 0,
                PaidOrders = 0,
                UnpaidOrders = 0,
                PartiallyPaidOrders = 0,
                LowStockProducts = 0,
                ExecutedAt = executedAt,
                Status = DailySummaryStatuses.Failed,
                ErrorMessage = exception.Message
            };

            _dailySummaryRepository.Add(failedSummary);
            await _dailySummaryRepository.SaveChangesAsync(cancellationToken);

            return new DailySummaryJobResult
            {
                SummaryDate = summaryDate,
                TotalOrders = 0,
                TotalRevenue = 0,
                PaidOrders = 0,
                UnpaidOrders = 0,
                PartiallyPaidOrders = 0,
                LowStockProducts = 0,
                ExecutedAt = executedAt,
                Status = DailySummaryStatuses.Failed,
                ErrorMessage = exception.Message
            };
        }
    }
}
