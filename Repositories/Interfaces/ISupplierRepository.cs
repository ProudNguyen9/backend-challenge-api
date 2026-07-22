using BackendChallenge.Api.Models.Entities;

namespace BackendChallenge.Api.Repositories.Interfaces;

public interface ISupplierRepository
{
    Task<bool> ExistsByCodeAsync(
        string code,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByPhoneAsync(
        string phone,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByEmailAsync(
        string email,
        CancellationToken cancellationToken = default);

    Task<Supplier> AddAsync(
        Supplier supplier,
        CancellationToken cancellationToken = default);

    Task<Supplier?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<(List<Supplier> Items, int TotalItems)> GetPagedAsync(
        string? search,
        int page,
        int limit,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        Supplier supplier,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Supplier supplier,
        CancellationToken cancellationToken = default);

    Task<bool> HasPurchaseOrdersAsync(
        Guid supplierId,
        CancellationToken cancellationToken = default);
}
