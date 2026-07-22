using BackendChallenge.Api.Data;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace BackendChallenge.Api.Repositories;

public class CustomerRepository : ICustomerRepository
{
    private readonly AppDbContext _dbContext;

    public CustomerRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> ExistsByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Customers.AnyAsync(
            x => x.Code == code && !x.IsDeleted,
            cancellationToken);
    }

    public Task<bool> ExistsByPhoneAsync(
        string phone,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Customers.AnyAsync(
            x => x.Phone == phone && !x.IsDeleted,
            cancellationToken);
    }

    public Task<bool> ExistsByEmailAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Customers.AnyAsync(
            x => x.Email == email && !x.IsDeleted,
            cancellationToken);
    }

    public async Task<Customer> AddAsync(
        Customer customer,
        CancellationToken cancellationToken = default)
    {
        await _dbContext.Customers.AddAsync(
            customer,
            cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return customer;
    }
    public async Task<Customer?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == id && !x.IsDeleted,
                cancellationToken);
    }
    public async Task<List<Customer>?> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Customers
            .Where(x => !x.IsDeleted)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<(List<Customer> Items, int TotalItems)> GetPagedAsync(
        string? search,
        int page,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Customers
            .Where(x => !x.IsDeleted)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalizedSearch = search.Trim();
            query = query.Where(x =>
                x.Name.Contains(normalizedSearch) ||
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
    public async Task UpdateAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        _dbContext.Customers.Update(customer);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        customer.IsActive = false;
        customer.IsDeleted = true;
        customer.DeletedAt = DateTimeOffset.UtcNow;
        _dbContext.Customers.Update(customer);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<bool> HasSalesOrdersAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        return _dbContext.SalesOrders.AnyAsync(x => x.CustomerId == customerId, cancellationToken);
    }

}
