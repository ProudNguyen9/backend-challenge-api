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

    public Task<Inventory?> GetByProductIdForUpdateAsync(
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Inventory
            .FromSqlInterpolated($@"
                SELECT *
                FROM ""Inventory""
                WHERE ""ProductId"" = {productId}
                FOR UPDATE")
            .Include(x => x.Product)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<(List<StockTransaction> Items, int TotalItems)> GetTransactionsAsync(
        Guid? productId,
        string? transactionType,
        DateTimeOffset? fromDate,
        DateTimeOffset? toDate,
        int page,
        int limit,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.StockTransactions
             .Include(x => x.Product)
             .AsNoTracking()
             .AsQueryable();

        if (productId.HasValue)
        {
            query = query.Where(x => x.ProductId == productId.Value);
        }

        if (!string.IsNullOrWhiteSpace(transactionType))
        {
            query = query.Where(x => x.TransactionType == transactionType);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(x => x.CreatedAt >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(x => x.CreatedAt <= toDate.Value);
        }

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * limit)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return (items, totalItems);
    }

    public Task<bool> ProductExistsAsync(Guid productId, CancellationToken cancellationToken)
    {
        return _dbContext.Products.AnyAsync(p => p.Id == productId, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }

    public void ClearTrackedChanges()
    {
        _dbContext.ChangeTracker.Clear();
    }

    public async Task<(List<Inventory> Items, int TotalItems)> GetLowStockInventoriesAsync(
        int page,
        int limit,
        CancellationToken cancellationToken,
        decimal? threshold)
    {
        var query = _dbContext.Inventory
            .Include(i => i.Product)
            .AsNoTracking()
            .Where(x => x.Quantity <= (threshold ?? x.Product.MinimumStock));

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(i => i.Quantity)
            .ThenBy(i => i.Product.Name)
            .Skip((page - 1) * limit)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return (items, totalItems);
    }

    public Task UpdateInventoryAsync(
     Inventory inventory,
     CancellationToken cancellationToken
    )
    {
        _dbContext.Inventory.Update(inventory);

        return Task.CompletedTask;
    }


}
