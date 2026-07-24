using BackendChallenge.Api.Data;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace BackendChallenge.Api.Repositories;

public class SupplierRepository : ISupplierRepository
{
    private readonly AppDbContext _dbContext;

    public SupplierRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> ExistsByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Suppliers.AnyAsync(
            x => x.Code == code && !x.IsDeleted,
            cancellationToken);
    }

    public Task<bool> ExistsByPhoneAsync(
        string phone,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Suppliers.AnyAsync(
            x => x.Phone == phone && !x.IsDeleted,
            cancellationToken);
    }

    public Task<bool> ExistsByEmailAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Suppliers.AnyAsync(
            x => x.Email == email && !x.IsDeleted,
            cancellationToken);
    }

    public async Task<Supplier> AddAsync(
        Supplier supplier,
        CancellationToken cancellationToken = default)
    {
        await _dbContext.Suppliers.AddAsync(supplier, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return supplier;
    }

    public Task<Supplier?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Suppliers
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == id && !x.IsDeleted,
                cancellationToken);
    }

    public async Task<(List<Supplier> Items, int TotalItems)> GetPagedAsync(
        string? search,
        int page,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Suppliers
            .Where(x => !x.IsDeleted)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalizedSearch = search.Trim();
            query = query.Where(x =>
                x.Name.Contains(normalizedSearch) ||
                x.Code.Contains(normalizedSearch) ||
                (x.Email != null && x.Email.Contains(normalizedSearch)) ||
                (x.Phone != null && x.Phone.Contains(normalizedSearch)));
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
        Supplier supplier,
        CancellationToken cancellationToken = default)
    {
        _dbContext.Suppliers.Update(supplier);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        Supplier supplier,
        CancellationToken cancellationToken = default)
    {
        supplier.IsActive = false;
        supplier.IsDeleted = true;
        supplier.DeletedAt = DateTimeOffset.UtcNow;
        _dbContext.Suppliers.Update(supplier);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<bool> HasPurchaseOrdersAsync(
        Guid supplierId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.PurchaseOrders.AnyAsync(
            x => x.SupplierId == supplierId,
            cancellationToken);
    }
}
