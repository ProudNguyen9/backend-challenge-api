using BackendChallenge.Api.Models.Entities;

namespace BackendChallenge.Api.Repositories.Interfaces;

public interface ICustomerRepository
{
    Task<bool> ExistsByCodeAsync(
        string code,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByPhoneAsync(
        string phone,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsByEmailAsync(
        string email,
        CancellationToken cancellationToken = default);

    Task<Customer> AddAsync(
        Customer customer,
        CancellationToken cancellationToken = default);
    Task<Customer?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<List<Customer>?> GetAllAsync(CancellationToken cancellationToken = default);
    Task<(List<Customer> Items, int TotalItems)> GetPagedAsync(
        string? search,
        int page,
        int limit,
        CancellationToken cancellationToken = default);
    Task UpdateAsync(Customer customer, CancellationToken cancellationToken = default);

    Task DeleteAsync(Customer customer, CancellationToken cancellationToken = default);

    Task<bool> HasSalesOrdersAsync(Guid customerId, CancellationToken cancellationToken = default);

}
