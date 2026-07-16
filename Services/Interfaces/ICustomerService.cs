using BackendChallenge.Api.Models.Dtos.Customers;

namespace BackendChallenge.Api.Services.Interfaces;

public interface ICustomerService
{
    Task<CustomerResponse> CreateAsync(CreateCustomerRequest request,CancellationToken cancellationToken = default);
        Task<CustomerResponse?> GetByIdAsync( Guid id,CancellationToken cancellationToken = default);
        Task<List<CustomerResponse>?> GetAllAsync( CancellationToken cancellationToken = default);
        Task<CustomerResponse?> UpdateAsync( Guid id,UpdateCustomerRequest request, CancellationToken cancellationToken = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}