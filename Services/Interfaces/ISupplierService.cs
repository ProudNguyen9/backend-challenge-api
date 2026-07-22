using BackendChallenge.Api.Models.Dtos.Suppliers;
using BackendChallenge.Api.Models.Responses;

namespace BackendChallenge.Api.Services.Interfaces;

public interface ISupplierService
{
    Task<SupplierResponse> CreateAsync(
        Guid? userId,
        CreateSupplierRequest request,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<SupplierResponse>> GetAllAsync(
        SupplierQueryRequest request,
        CancellationToken cancellationToken = default);

    Task<SupplierResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<SupplierResponse?> UpdateAsync(
        Guid id,
        Guid? userId,
        UpdateSupplierRequest request,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        Guid id,
        Guid? userId,
        CancellationToken cancellationToken = default);
}
