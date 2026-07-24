using BackendChallenge.Api.Models.Entities;

namespace BackendChallenge.Api.Repositories.Interfaces;

public interface IUnitRepository
{
    Task<bool> ExistsByNameAsync(
        string name,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsBySymbolAsync(
        string symbol,
        CancellationToken cancellationToken = default);

    Task<Unit> AddAsync(
        Unit unit,
        CancellationToken cancellationToken = default);

    Task<Unit?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<List<Unit>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<(List<Unit> Items, int TotalItems)> GetPagedAsync(
        string? search,
        int page,
        int limit,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        Unit unit,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Unit unit,
        CancellationToken cancellationToken = default);

    Task<bool> HasProductsAsync(
        Guid unitId,
        CancellationToken cancellationToken = default);
}
