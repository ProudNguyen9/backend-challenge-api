using BackendChallenge.Api.Models.Dtos.Categories;
using BackendChallenge.Api.Models.Responses;

namespace BackendChallenge.Api.Services.Interfaces;

public interface ICategoryService
{
    Task<CategoryResponse> CreateAsync(
        Guid? userId,
        CreateCategoryRequest request,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<CategoryResponse>> GetAllAsync(
        CategoryQueryRequest request,
        CancellationToken cancellationToken = default);

    Task<CategoryResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<CategoryResponse?> UpdateAsync(
        Guid id,
        Guid? userId,
        UpdateCategoryRequest request,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        Guid id,
        Guid? userId,
        CancellationToken cancellationToken = default);
}
