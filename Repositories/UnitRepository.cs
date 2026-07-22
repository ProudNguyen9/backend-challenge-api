using BackendChallenge.Api.Data;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace BackendChallenge.Api.Repositories;

public class UnitRepository : IUnitRepository
{
    private readonly AppDbContext _dbContext;

    public UnitRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> ExistsByNameAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Units.AnyAsync(
            x => x.Name == name && !x.IsDeleted,
            cancellationToken);
    }

    public Task<bool> ExistsBySymbolAsync(
        string symbol,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Units.AnyAsync(
            x => x.Symbol == symbol && !x.IsDeleted,
            cancellationToken);
    }

    public async Task<Unit> AddAsync(
        Unit unit,
        CancellationToken cancellationToken = default)
    {
        await _dbContext.Units.AddAsync(unit, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return unit;
    }

    public Task<Unit?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Units
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == id && x.IsActive && !x.IsDeleted,
                cancellationToken);
    }

    public Task<List<Unit>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Units
            .AsNoTracking()
            .Where(x => x.IsActive && !x.IsDeleted)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<(List<Unit> Items, int TotalItems)> GetPagedAsync(
        string? search,
        int page,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Units
            .AsNoTracking()
            .Where(x => x.IsActive && !x.IsDeleted)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalizedSearch = search.Trim();
            query = query.Where(x =>
                x.Name.Contains(normalizedSearch) ||
                x.Symbol.Contains(normalizedSearch));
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
        Unit unit,
        CancellationToken cancellationToken = default)
    {
        _dbContext.Units.Update(unit);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        Unit unit,
        CancellationToken cancellationToken = default)
    {
        unit.IsActive = false;
        unit.IsDeleted = true;
        unit.DeletedAt = DateTimeOffset.UtcNow;
        _dbContext.Units.Update(unit);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<bool> HasProductsAsync(
        Guid unitId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Products.AnyAsync(
            x => x.UnitId == unitId,
            cancellationToken);
    }
}
