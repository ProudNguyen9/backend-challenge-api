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

    public Task<Inventory?> GetInventoryByProductIdAsync(Guid productId, CancellationToken cancellationToken)
    {
        return _dbContext.Inventory
            .Include(x => x.Product)
            .FirstOrDefaultAsync(x => x.ProductId == productId, cancellationToken);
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
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public Task<SalesOrder?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return _dbContext.SalesOrders
            .Include(x => x.Customer)
            .Include(x => x.Items)
                .ThenInclude(x => x.Product)
            .Include(x => x.Payments)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken)
    {
        return _dbContext.SalesOrders
            .AnyAsync(x => x.Id == id, cancellationToken);
    }

    public Task<SalesOrder?> GetByIdWithPaymentsAsync(Guid id, CancellationToken cancellationToken)
    {
        return _dbContext.SalesOrders
            .Include(x => x.Payments)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task<List<Payment>> GetPaymentsBySalesOrderIdAsync(Guid salesOrderId, CancellationToken cancellationToken)
    {
        return _dbContext.Payments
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
