using BackendChallenge.Api.Data;
using BackendChallenge.Api.Models.Constants;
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
        .Include(order => order.Payments)
        .Where(order => order.Status == OrderStatuses.Confirmed);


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
    public Task<List<SalesOrder>> GetSalesOrdersForExportAsync(
    DateTimeOffset? fromDate,
    DateTimeOffset? toDate,
    CancellationToken cancellationToken = default)
    {
        var query = _dbContext.SalesOrders
            .AsNoTracking()
            .Include(order => order.Customer)
            .Include(order => order.Creator)
            .Include(order => order.Items)
                .ThenInclude(item => item.Product)
                    .ThenInclude(product => product.Category)
            .Include(order => order.Items)
                .ThenInclude(item => item.Product)
                    .ThenInclude(product => product.Unit)
            .Where(order => order.Status == OrderStatuses.Confirmed);

        if (fromDate.HasValue)
        {
            query = query.Where(order => order.OrderDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(order => order.OrderDate <= toDate.Value);
        }

        return query
            .OrderBy(order => order.OrderDate)
            .ThenBy(order => order.OrderNumber)
            .ToListAsync(cancellationToken);
    }

}
