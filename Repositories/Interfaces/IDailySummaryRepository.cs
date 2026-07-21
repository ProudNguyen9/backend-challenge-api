using BackendChallenge.Api.Models.Entities;

namespace BackendChallenge.Api.Repositories.Interfaces;

public interface IDailySummaryRepository
{
    Task<List<SalesOrder>> GetSalesOrdersByDateAsync(
        DateOnly summaryDate,
        CancellationToken cancellationToken = default);

    Task<int> CountLowStockProductsAsync(
        CancellationToken cancellationToken = default);

    Task<DailySummary?> GetBySummaryDateAsync(
        DateOnly summaryDate,
        CancellationToken cancellationToken = default);

    void Add(DailySummary dailySummary);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
