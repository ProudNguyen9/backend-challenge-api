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
            x => x.Sku == sku,
            cancellationToken);
    }

    public Task<bool> CategoryExistsAsync(
        Guid categoryId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Categories.AnyAsync(
            x => x.Id == categoryId && x.IsActive,
            cancellationToken);
    }

    public Task<bool> UnitExistsAsync(
        Guid unitId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Units.AnyAsync(
            x => x.Id == unitId && x.IsActive,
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
            .FirstOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);
    }

    public Task<List<Product>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Products
            .Include(x => x.Category)
            .Include(x => x.Unit)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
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

    public async Task DeleteAsync(
        Product product,
        CancellationToken cancellationToken = default)
    {
        _dbContext.Products.Remove(product);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
