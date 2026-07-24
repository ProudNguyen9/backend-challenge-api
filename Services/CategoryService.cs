using AutoMapper;
using BackendChallenge.Api.Exceptions;
using BackendChallenge.Api.Models.Dtos.Categories;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Models.Responses;
using BackendChallenge.Api.Repositories.Interfaces;
using BackendChallenge.Api.Services.Interfaces;
using FluentValidation;

namespace BackendChallenge.Api.Services;

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categoryRepository;
    private readonly IMapper _mapper;
    private readonly IValidator<CreateCategoryRequest> _createValidator;
    private readonly IValidator<UpdateCategoryRequest> _updateValidator;

    public CategoryService(
        ICategoryRepository categoryRepository,
        IMapper mapper,
        IValidator<CreateCategoryRequest> createValidator,
        IValidator<UpdateCategoryRequest> updateValidator)
    {
        _categoryRepository = categoryRepository;
        _mapper = mapper;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<CategoryResponse> CreateAsync(
        Guid? userId,
        CreateCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        await _createValidator.ValidateAndThrowAsync(request, cancellationToken);

        var normalizedRequest = NormalizeRequest(request);
        await EnsureUniqueNameAsync(normalizedRequest.Name, cancellationToken: cancellationToken);

        var category = _mapper.Map<Category>(normalizedRequest);
        category.IsActive = true;
        category.CreatedAt = DateTimeOffset.UtcNow;
        category.CreatedBy = userId;

        var createdCategory = await _categoryRepository.AddAsync(category, cancellationToken);

        return _mapper.Map<CategoryResponse>(createdCategory);
    }

    public async Task<PagedResponse<CategoryResponse>> GetAllAsync(
        CategoryQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var limit = request.Limit < 1 ? 10 : Math.Min(request.Limit, 100);

        var (categories, totalItems) = await _categoryRepository.GetPagedAsync(
            request.Search,
            page,
            limit,
            cancellationToken);

        var items = _mapper.Map<List<CategoryResponse>>(categories);
        var totalPages = (int)Math.Ceiling(totalItems / (double)limit);

        return new PagedResponse<CategoryResponse>
        {
            Items = items,
            Page = page,
            Limit = limit,
            TotalItems = totalItems,
            TotalPages = totalPages,
            HasNextPage = page < totalPages,
            HasPreviousPage = page > 1
        };
    }

    public async Task<CategoryResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetByIdAsync(id, cancellationToken);

        return category is null
            ? null
            : _mapper.Map<CategoryResponse>(category);
    }

    public async Task<CategoryResponse?> UpdateAsync(
        Guid id,
        Guid? userId,
        UpdateCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        await _updateValidator.ValidateAndThrowAsync(request, cancellationToken);

        var category = await _categoryRepository.GetByIdAsync(id, cancellationToken);
        if (category is null)
        {
            return null;
        }

        var normalizedRequest = NormalizeRequest(request);
        await EnsureUniqueNameAsync(
            normalizedRequest.Name,
            category.Name,
            cancellationToken);

        _mapper.Map(normalizedRequest, category);
        category.UpdatedAt = DateTimeOffset.UtcNow;
        category.UpdatedBy = userId;

        await _categoryRepository.UpdateAsync(category, cancellationToken);

        return _mapper.Map<CategoryResponse>(category);
    }

    public async Task<bool> DeleteAsync(
        Guid id,
        Guid? userId,
        CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetByIdAsync(id, cancellationToken);
        if (category is null)
        {
            return false;
        }

        var hasProducts = await _categoryRepository.HasProductsAsync(id, cancellationToken);
        if (hasProducts)
        {
            throw new AppException(
                "Cannot delete category because it is being used by products.",
                StatusCodes.Status409Conflict);
        }

        category.DeletedBy = userId;
        await _categoryRepository.DeleteAsync(category, cancellationToken);

        return true;
    }

    private async Task EnsureUniqueNameAsync(
        string name,
        string? currentName = null,
        CancellationToken cancellationToken = default)
    {
        var exists = await _categoryRepository.ExistsByNameAsync(name, cancellationToken);

        if (exists && name != currentName)
        {
            throw new AppException(
                "Category name already exists.",
                StatusCodes.Status409Conflict);
        }
    }

    private static string? NormalizeNullable(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static CreateCategoryRequest NormalizeRequest(CreateCategoryRequest request)
    {
        return new CreateCategoryRequest
        {
            Name = request.Name.Trim(),
            Description = NormalizeNullable(request.Description)
        };
    }

    private static UpdateCategoryRequest NormalizeRequest(UpdateCategoryRequest request)
    {
        return new UpdateCategoryRequest
        {
            Name = request.Name.Trim(),
            Description = NormalizeNullable(request.Description),
            IsActive = request.IsActive
        };
    }
}
