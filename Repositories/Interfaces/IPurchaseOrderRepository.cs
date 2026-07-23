using BackendChallenge.Api.Models.Entities;

namespace BackendChallenge.Api.Repositories.Interfaces;

public interface IPurchaseOrderRepository
{
    Task<bool> SupplierExistsAsync(Guid supplierId, CancellationToken cancellationToken);
    Task AddAsync(PurchaseOrder purchaseOrder, CancellationToken cancellationToken);

    Task<PurchaseOrder?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<(List<PurchaseOrder> Items, int TotalItems)> GetPagedAsync(
        string? status,
        DateTimeOffset? fromDate,
        DateTimeOffset? toDate,
        int page,
        int limit,
        CancellationToken cancellationToken);
    Task<PurchaseOrder?> GetByIdForUpdateAsync(
        Guid id,
        CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
