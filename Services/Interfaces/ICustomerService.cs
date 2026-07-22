using BackendChallenge.Api.Models.Dtos.Customers;
using BackendChallenge.Api.Models.Responses;

namespace BackendChallenge.Api.Services.Interfaces;

public interface ICustomerService
{
    Task<CustomerResponse> CreateAsync(Guid? userId, CreateCustomerRequest request, CancellationToken cancellationToken = default);
    Task<CustomerResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PagedResponse<CustomerResponse>> GetAllAsync(CustomerQueryRequest request, CancellationToken cancellationToken = default);
    Task<CustomerResponse?> UpdateAsync(Guid id, Guid? userId, UpdateCustomerRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, Guid? userId, CancellationToken cancellationToken = default);
}
