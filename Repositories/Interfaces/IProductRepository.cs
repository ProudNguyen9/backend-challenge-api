using BackendChallenge.Api.Models.Entities;

namespace BackendChallenge.Api.Repositories.Interfaces;

public interface IProductRepository
{
    Task<bool> ExistsBySkuAsync(
        string sku,
        CancellationToken cancellationToken = default);

    Task<bool> CategoryExistsAsync(
        Guid categoryId,
        CancellationToken cancellationToken = default);

    Task<bool> UnitExistsAsync(
        Guid unitId,
        CancellationToken cancellationToken = default);

    Task<Product> AddAsync(
        Product product,
        CancellationToken cancellationToken = default);

    Task<Product?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<List<Product>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<(List<Product> Items, int TotalItems)> GetPagedAsync(
        string? search,
        Guid? categoryId,
        int page,
        int limit,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        Product product,
        CancellationToken cancellationToken = default);

    Task<bool> HasTransactionsAsync(
        Guid productId,
        CancellationToken cancellationToken = default);

    Task DeactivateAsync(
        Product product,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Product product,
        CancellationToken cancellationToken = default);
    Task<List<Guid>> GetExistingIdsAsync(
    IReadOnlyCollection<Guid> productIds,
    CancellationToken cancellationToken = default);
}
