using BackendChallenge.Api.Data;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
namespace BackendChallenge.Api.Repositories;

public class InventoryRepository : IInventoryRepository
{
    private readonly AppDbContext _dbContext;
    public InventoryRepository(AppDbContext _dbContex)
    {
        _dbContext = _dbContex;
    }
    public async Task AddInventoryAsync(
       Inventory inventory,
       CancellationToken cancellationToken)
    {
        await _dbContext.Inventory.AddAsync(inventory, cancellationToken);
    }

    public async Task AddTransactionAsync(
    StockTransaction transaction,
    CancellationToken cancellationToken)
    {
        await _dbContext.StockTransactions.AddAsync(transaction, cancellationToken);
    }


    public Task<Inventory?> GetByProductIdAsync(Guid productId, CancellationToken cancellationToken)
    {
        return _dbContext.Inventory
            .Include(x => x.Product)
            .FirstOrDefaultAsync(
                x => x.ProductId == productId,
                cancellationToken);
    }

    public Task<List<StockTransaction>> GetTransactionsAsync(CancellationToken cancellationToken)
    {
        return _dbContext.StockTransactions
             .Include(x => x.Product)
             .OrderByDescending(x => x.CreatedAt)
             .ToListAsync(cancellationToken);
    }

    public Task<bool> ProductExistsAsync(Guid productId, CancellationToken cancellationToken)
    {
        return _dbContext.Products.AnyAsync(p => p.Id == productId, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateInventoryAsync(
     Inventory inventory,
     CancellationToken cancellationToken)
    {
        _dbContext.Inventory.Update(inventory);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<Inventory>> GetLowStockInventoriesAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Inventory
            .Include(i => i.Product)
            .Where(i => i.Product != null && i.Quantity <= i.Product.MinimumStock)
            .ToListAsync(cancellationToken);
    }


}
