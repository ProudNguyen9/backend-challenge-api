using BackendChallenge.Api.Data;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace BackendChallenge.Api.Repositories;

public class ReportRepository : IReportRepository
{
    private readonly AppDbContext _dbContext;

    public ReportRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<SalesOrder>> GetConfirmedSalesOrdersAsync(
        DateTimeOffset? fromDate,
        DateTimeOffset? toDate,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.SalesOrders
            .AsNoTracking()
            .Where(order => order.Status == "CONFIRMED");

        if (fromDate.HasValue)
        {
            query = query.Where(order => order.OrderDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(order => order.OrderDate <= toDate.Value);
        }

        return query
            .OrderByDescending(order => order.OrderDate)
            .ToListAsync(cancellationToken);
    }
}
