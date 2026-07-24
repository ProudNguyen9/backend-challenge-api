using BackendChallenge.Api.Data;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace BackendChallenge.Api.Repositories;

public class PurchaseOrderRepository : IPurchaseOrderRepository
{
    private readonly AppDbContext _dbContext;

    public PurchaseOrderRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> SupplierExistsAsync(Guid supplierId, CancellationToken cancellationToken)
    {
        return _dbContext.Suppliers
            .AnyAsync(x => x.Id == supplierId, cancellationToken);
    }

    public async Task AddAsync(PurchaseOrder purchaseOrder, CancellationToken cancellationToken)
    {
        await _dbContext.PurchaseOrders
            .AddAsync(purchaseOrder, cancellationToken);
    }



    public Task<PurchaseOrder?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return _dbContext.PurchaseOrders
            .AsNoTracking()
            .Include(x => x.Supplier)
            .Include(x => x.Items)
                .ThenInclude(x => x.Product)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<(List<PurchaseOrder> Items, int TotalItems)> GetPagedAsync(
        string? status,
        DateTimeOffset? fromDate,
        DateTimeOffset? toDate,
        int page,
        int limit,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.PurchaseOrders
            .Include(x => x.Supplier)
            .Include(x => x.Items)
                .ThenInclude(x => x.Product)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            var normalizedStatus = status.Trim().ToUpperInvariant();
            query = query.Where(x => x.Status.ToUpper() == normalizedStatus);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(x => x.OrderDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(x => x.OrderDate <= toDate.Value);
        }

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * limit)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return (items, totalItems);
    }
    public Task<PurchaseOrder?> GetByIdForUpdateAsync(
    Guid id,
    CancellationToken cancellationToken = default)
    {
        return _dbContext.PurchaseOrders
            .FromSqlInterpolated($@"
            SELECT *
            FROM ""PurchaseOrders""
            WHERE ""Id"" = {id}
            FOR UPDATE")
            .Include(x => x.Items)
            .Include(x => x.Supplier)
            .FirstOrDefaultAsync(cancellationToken);
    }


    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
