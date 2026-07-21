using BackendChallenge.Api.Data;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace BackendChallenge.Api.Repositories;

public class DailySummaryRepository : IDailySummaryRepository
{
    private readonly AppDbContext _dbContext;

    public DailySummaryRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<SalesOrder>> GetSalesOrdersByDateAsync(
        DateOnly summaryDate,
        CancellationToken cancellationToken = default)
    {
        var fromDate = summaryDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toDate = summaryDate.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        return _dbContext.SalesOrders
            .AsNoTracking()
            .Where(order =>
                order.Status == "CONFIRMED" &&
                order.OrderDate >= fromDate &&
                order.OrderDate < toDate)
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountLowStockProductsAsync(
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Inventory
            .AsNoTracking()
            .Where(inventory =>
                inventory.Product != null &&
                inventory.Quantity <= inventory.Product.MinimumStock)
            .CountAsync(cancellationToken);
    }

    public Task<DailySummary?> GetBySummaryDateAsync(
        DateOnly summaryDate,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.DailySummaries
            .FirstOrDefaultAsync(
                dailySummary => dailySummary.SummaryDate == summaryDate,
                cancellationToken);
    }

    public void Add(DailySummary dailySummary)
    {
        _dbContext.DailySummaries.Add(dailySummary);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
