using BackendChallenge.Api.Models.Entities;

namespace BackendChallenge.Api.Repositories.Interfaces;

public interface ISalesOrderRepository
{
    Task<bool> CustomerExistsAsync(Guid customerId, CancellationToken cancellationToken);
    Task<bool> ProductExistsAsync(Guid productId, CancellationToken cancellationToken);
    Task<Customer?> GetCustomerByIdAsync(Guid customerId, CancellationToken cancellationToken);
    Task<Product?> GetProductByIdAsync(Guid productId, CancellationToken cancellationToken);
    Task<List<Product>> GetProductsByIdsAsync(
        IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken);
    Task<Inventory?> GetInventoryByProductIdAsync(Guid productId, CancellationToken cancellationToken);
    Task<List<Inventory>> GetInventoriesByProductIdsAsync(
        IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken);
    Task AddAsync(SalesOrder salesOrder, CancellationToken cancellationToken);
    Task<List<SalesOrder>> GetAllAsync(CancellationToken cancellationToken);
    Task<SalesOrder?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<(List<SalesOrder> Items, int TotalItems)> GetPagedAsync(
        string? status,
        DateTimeOffset? fromDate,
        DateTimeOffset? toDate,
        int page,
        int limit,
        CancellationToken cancellationToken);
    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken);
    Task<SalesOrder?> GetByIdForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default);
    Task<SalesOrder?> GetByIdWithPaymentsAsync(Guid id, CancellationToken cancellationToken);
    Task<List<Payment>> GetPaymentsBySalesOrderIdAsync(Guid salesOrderId, CancellationToken cancellationToken);
    Task AddPaymentAsync(Payment payment, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
