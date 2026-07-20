using BackendChallenge.Api.Models.Dtos.Suppliers;

namespace BackendChallenge.Api.Services.Interfaces;

public interface ISupplierService
{
    Task<SupplierResponse> CreateAsync(
        CreateSupplierRequest request,
        CancellationToken cancellationToken = default);

    Task<List<SupplierResponse>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<SupplierResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<SupplierResponse?> UpdateAsync(
        Guid id,
        UpdateSupplierRequest request,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
