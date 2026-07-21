using BackendChallenge.Api.Models.Entities;

namespace BackendChallenge.Api.Repositories.Interfaces;

public interface IInventoryRepository
{
    Task<bool> ProductExistsAsync(Guid productId, CancellationToken cancellationToken);
    Task<Inventory?> GetByProductIdAsync(Guid productId, CancellationToken cancellationToken);
    Task AddInventoryAsync(Inventory inventory, CancellationToken cancellationToken);
    Task UpdateInventoryAsync(Inventory inventory, CancellationToken cancellationToken);
    Task<List<StockTransaction>> GetTransactionsAsync(CancellationToken cancellationToken);
    Task AddTransactionAsync(StockTransaction transaction, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
    Task<List<Inventory>> GetLowStockInventoriesAsync(decimal threshold, CancellationToken cancellationToken);
}
