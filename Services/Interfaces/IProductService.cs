using BackendChallenge.Api.Models.Dtos.Products;
using BackendChallenge.Api.Models.Responses;

namespace BackendChallenge.Api.Services.Interfaces;

public interface IProductService
{
    Task<ProductResponse> CreateAsync(
        Guid? userId,
        CreateProductRequest request,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<ProductResponse>> GetAllAsync(
        ProductQueryRequest request,
        CancellationToken cancellationToken = default);

    Task<ProductResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<ProductResponse?> UpdateAsync(
        Guid id,
        Guid? userId,
        UpdateProductRequest request,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        Guid id,
        Guid? userId,
        CancellationToken cancellationToken = default);
}
