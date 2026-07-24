using BackendChallenge.Api.Data;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace BackendChallenge.Api.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly AppDbContext _dbContext;

    public ProductRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> ExistsBySkuAsync(
        string sku,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Products.AnyAsync(
            x => x.Sku == sku && !x.IsDeleted,
            cancellationToken);
    }

    public Task<bool> CategoryExistsAsync(
        Guid categoryId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Categories.AnyAsync(
            x => x.Id == categoryId && x.IsActive && x.DeletedAt == null,
            cancellationToken);
    }

    public Task<bool> UnitExistsAsync(
        Guid unitId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Units.AnyAsync(
            x => x.Id == unitId && x.IsActive && !x.IsDeleted,
            cancellationToken);
    }

    public async Task<Product> AddAsync(
        Product product,
        CancellationToken cancellationToken = default)
    {
        await _dbContext.Products.AddAsync(product, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await _dbContext.Products
            .Include(x => x.Category)
            .Include(x => x.Unit)
            .FirstAsync(x => x.Id == product.Id, cancellationToken);
    }

    public Task<Product?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Products
            .Include(x => x.Category)
            .Include(x => x.Unit)
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == id && !x.IsDeleted,
                cancellationToken);
    }

    public Task<List<Product>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Products
            .Include(x => x.Category)
            .Include(x => x.Unit)
            .AsNoTracking()
            .Where(x => !x.IsDeleted)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<(List<Product> Items, int TotalItems)> GetPagedAsync(
        string? search,
        Guid? categoryId,
        int page,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Products
            .Include(x => x.Category)
            .Include(x => x.Unit)
            .AsNoTracking()
            .Where(x => !x.IsDeleted)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalizedSearch = search.Trim();
            query = query.Where(x =>
                x.Name.Contains(normalizedSearch) ||
                x.Sku.Contains(normalizedSearch));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(x => x.CategoryId == categoryId.Value);
        }

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * limit)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return (items, totalItems);
    }

    public async Task UpdateAsync(
        Product product,
        CancellationToken cancellationToken = default)
    {
        _dbContext.Products.Update(product);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await _dbContext.Entry(product).Reference(x => x.Category).LoadAsync(cancellationToken);
        await _dbContext.Entry(product).Reference(x => x.Unit).LoadAsync(cancellationToken);
    }

    public async Task<bool> HasTransactionsAsync(
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Inventory.AnyAsync(x => x.ProductId == productId, cancellationToken) ||
            await _dbContext.PurchaseOrderItems.AnyAsync(x => x.ProductId == productId, cancellationToken) ||
            await _dbContext.SalesOrderItems.AnyAsync(x => x.ProductId == productId, cancellationToken) ||
            await _dbContext.StockTransactions.AnyAsync(x => x.ProductId == productId, cancellationToken);
    }

    public async Task DeactivateAsync(
        Product product,
        CancellationToken cancellationToken = default)
    {
        product.IsActive = false;
        product.UpdatedAt = DateTimeOffset.UtcNow;
        _dbContext.Products.Update(product);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        Product product,
        CancellationToken cancellationToken = default)
    {
        product.IsActive = false;
        product.IsDeleted = true;
        product.DeletedAt = DateTimeOffset.UtcNow;
        _dbContext.Products.Update(product);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
    public Task<List<Guid>> GetExistingIdsAsync(
    IReadOnlyCollection<Guid> productIds,
    CancellationToken cancellationToken = default)
    {
        return _dbContext.Products
            .Where(x => productIds.Contains(x.Id) && !x.IsDeleted && x.IsActive)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);
    }

}
