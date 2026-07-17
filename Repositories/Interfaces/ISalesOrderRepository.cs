using BackendChallenge.Api.Models.Entities;

namespace BackendChallenge.Api.Repositories.Interfaces;

public interface ISalesOrderRepository
{
    Task<bool> CustomerExistsAsync(Guid customerId, CancellationToken cancellationToken);
    Task<bool> ProductExistsAsync(Guid productId, CancellationToken cancellationToken);
    Task<Customer?> GetCustomerByIdAsync(Guid customerId, CancellationToken cancellationToken);
    Task<Product?> GetProductByIdAsync(Guid productId, CancellationToken cancellationToken);
    Task<Inventory?> GetInventoryByProductIdAsync(Guid productId, CancellationToken cancellationToken);
    Task AddAsync(SalesOrder salesOrder, CancellationToken cancellationToken);
    Task<List<SalesOrder>> GetAllAsync(CancellationToken cancellationToken);
    Task<SalesOrder?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
