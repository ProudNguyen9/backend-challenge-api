using BackendChallenge.Api.Data;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace BackendChallenge.Api.Repositories;

public class SalesOrderRepository : ISalesOrderRepository
{
    private readonly AppDbContext _dbContext;

    public SalesOrderRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> CustomerExistsAsync(Guid customerId, CancellationToken cancellationToken)
    {
        return _dbContext.Customers
            .AnyAsync(x => x.Id == customerId, cancellationToken);
    }

    public Task<bool> ProductExistsAsync(Guid productId, CancellationToken cancellationToken)
    {
        return _dbContext.Products
            .AnyAsync(x => x.Id == productId, cancellationToken);
    }

    public Task<Customer?> GetCustomerByIdAsync(Guid customerId, CancellationToken cancellationToken)
    {
        return _dbContext.Customers
            .FirstOrDefaultAsync(x => x.Id == customerId, cancellationToken);
    }

    public Task<Product?> GetProductByIdAsync(Guid productId, CancellationToken cancellationToken)
    {
        return _dbContext.Products
            .Include(x => x.Inventory)
            .FirstOrDefaultAsync(x => x.Id == productId, cancellationToken);
    }

    public Task<List<Product>> GetProductsByIdsAsync(
        IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken)
    {
        return _dbContext.Products
            .Where(x => productIds.Contains(x.Id) && !x.IsDeleted)
            .ToListAsync(cancellationToken);
    }

    public Task<Inventory?> GetInventoryByProductIdAsync(Guid productId, CancellationToken cancellationToken)
    {
        return _dbContext.Inventory
            .Include(x => x.Product)
            .FirstOrDefaultAsync(x => x.ProductId == productId, cancellationToken);
    }

    public Task<List<Inventory>> GetInventoriesByProductIdsAsync(
        IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken)
    {
        return _dbContext.Inventory
            .Where(x => productIds.Contains(x.ProductId))
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(SalesOrder salesOrder, CancellationToken cancellationToken)
    {
        await _dbContext.SalesOrders
            .AddAsync(salesOrder, cancellationToken);
    }

    public Task<List<SalesOrder>> GetAllAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SalesOrders
            .Include(x => x.Customer)
            .Include(x => x.Items)
                .ThenInclude(x => x.Product)
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public Task<SalesOrder?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return _dbContext.SalesOrders
            .AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.Items)
                .ThenInclude(x => x.Product)
            .Include(x => x.Payments)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<(List<SalesOrder> Items, int TotalItems)> GetPagedAsync(
        string? status,
        DateTimeOffset? fromDate,
        DateTimeOffset? toDate,
        int page,
        int limit,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.SalesOrders
            .Include(x => x.Customer)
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

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken)
    {
        return _dbContext.SalesOrders
            .AnyAsync(x => x.Id == id, cancellationToken);
    }

    public Task<SalesOrder?> GetByIdForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.SalesOrders
            .FromSqlInterpolated($@"
                SELECT *
                FROM ""SalesOrders""
                WHERE ""Id"" = {id}
                FOR UPDATE")
            .Include(x => x.Customer)
            .Include(x => x.Items)
                .ThenInclude(x => x.Product)
            .Include(x => x.Payments)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<SalesOrder?> GetByIdWithPaymentsAsync(Guid id, CancellationToken cancellationToken)
    {
        return _dbContext.SalesOrders
            .AsNoTracking()
            .Include(x => x.Payments)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task<List<Payment>> GetPaymentsBySalesOrderIdAsync(Guid salesOrderId, CancellationToken cancellationToken)
    {
        return _dbContext.Payments
            .AsNoTracking()
            .Where(x => x.SalesOrderId == salesOrderId)
            .OrderByDescending(x => x.PaidAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddPaymentAsync(Payment payment, CancellationToken cancellationToken)
    {
        await _dbContext.Payments.AddAsync(payment, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
