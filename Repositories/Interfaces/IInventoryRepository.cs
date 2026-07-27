using BackendChallenge.Api.Models.Entities;

namespace BackendChallenge.Api.Repositories.Interfaces;

public interface IInventoryRepository
{
    Task<bool> ProductExistsAsync(Guid productId, CancellationToken cancellationToken);
    Task<Inventory?> GetByProductIdAsync(Guid productId, CancellationToken cancellationToken);
    Task<Inventory?> GetByProductIdForUpdateAsync(
        Guid productId,
        CancellationToken cancellationToken = default);
    Task AddInventoryAsync(Inventory inventory, CancellationToken cancellationToken);
    Task UpdateInventoryAsync(Inventory inventory, CancellationToken cancellationToken);
    Task<(List<StockTransaction> Items, int TotalItems)> GetTransactionsAsync(
        Guid? productId,
        string? transactionType,
        DateTimeOffset? fromDate,
        DateTimeOffset? toDate,
        int page,
        int limit,
        CancellationToken cancellationToken);
    Task AddTransactionAsync(StockTransaction transaction, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
    Task<(List<Inventory> Items, int TotalItems)> GetLowStockInventoriesAsync(
        int page,
        int limit,
        CancellationToken cancellationToken,
        decimal? threshold = null);
    void ClearTrackedChanges();
}
