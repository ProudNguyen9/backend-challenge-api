using AutoMapper;
using BackendChallenge.Api.Exceptions;
using BackendChallenge.Api.Models.Dtos.Products;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Models.Responses;
using BackendChallenge.Api.Repositories.Interfaces;
using BackendChallenge.Api.Services.Interfaces;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BackendChallenge.Api.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;
    private readonly IMapper _mapper;
    private readonly IValidator<CreateProductRequest> _createValidator;
    private readonly IValidator<UpdateProductRequest> _updateValidator;

    public ProductService(
        IProductRepository productRepository,
        IMapper mapper,
        IValidator<CreateProductRequest> createValidator,
        IValidator<UpdateProductRequest> updateValidator)
    {
        _productRepository = productRepository;
        _mapper = mapper;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<ProductResponse> CreateAsync(
        Guid? userId,
        CreateProductRequest request,
        CancellationToken cancellationToken = default)
    {
        await _createValidator.ValidateAndThrowAsync(request, cancellationToken);

        var normalizedRequest = NormalizeRequest(request);
        await EnsureUniqueSkuAsync(normalizedRequest.Sku, cancellationToken: cancellationToken);
        await EnsureValidCategoryAsync(normalizedRequest.CategoryId, cancellationToken);
        await EnsureValidUnitAsync(normalizedRequest.UnitId, cancellationToken);

        var product = _mapper.Map<Product>(normalizedRequest);
        product.IsActive = true;
        product.CreatedAt = DateTimeOffset.UtcNow;
        product.CreatedBy = userId;

        Product createdProduct;

        try
        {
            createdProduct = await _productRepository.AddAsync(product, cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            throw new AppException(
                "SKU already exists.",
                StatusCodes.Status409Conflict);
        }

        return _mapper.Map<ProductResponse>(createdProduct);
    }

    public async Task<PagedResponse<ProductResponse>> GetAllAsync(
        ProductQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var limit = request.Limit < 1 ? 10 : Math.Min(request.Limit, 100);

        var (products, totalItems) = await _productRepository.GetPagedAsync(
            request.Search,
            request.CategoryId,
            page,
            limit,
            cancellationToken);

        var items = _mapper.Map<List<ProductResponse>>(products);
        var totalPages = (int)Math.Ceiling(totalItems / (double)limit);

        return new PagedResponse<ProductResponse>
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

    public async Task<ProductResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(id, cancellationToken);

        return product is null
            ? null
            : _mapper.Map<ProductResponse>(product);
    }

    public async Task<ProductResponse?> UpdateAsync(
        Guid id,
        Guid? userId,
        UpdateProductRequest request,
        CancellationToken cancellationToken = default)
    {
        await _updateValidator.ValidateAndThrowAsync(request, cancellationToken);

        var product = await _productRepository.GetByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return null;
        }

        var normalizedRequest = NormalizeRequest(request);
        await EnsureUniqueSkuAsync(
            normalizedRequest.Sku,
            product.Sku,
            cancellationToken);
        await EnsureValidCategoryAsync(normalizedRequest.CategoryId, cancellationToken);
        await EnsureValidUnitAsync(normalizedRequest.UnitId, cancellationToken);

        _mapper.Map(normalizedRequest, product);
        product.UpdatedAt = DateTimeOffset.UtcNow;
        product.UpdatedBy = userId;

        try
        {
            await _productRepository.UpdateAsync(product, cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            throw new AppException(
                "SKU already exists.",
                StatusCodes.Status409Conflict);
        }

        return _mapper.Map<ProductResponse>(product);
    }

    public async Task<bool> DeleteAsync(
        Guid id,
        Guid? userId,
        CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return false;
        }

        var hasTransactions = await _productRepository.HasTransactionsAsync(id, cancellationToken);
        if (hasTransactions)
        {
            product.UpdatedBy = userId;
            await _productRepository.DeactivateAsync(product, cancellationToken);
        }
        else
        {
            product.DeletedBy = userId;
            await _productRepository.DeleteAsync(product, cancellationToken);
        }

        return true;
    }

    private async Task EnsureUniqueSkuAsync(
        string sku,
        string? currentSku = null,
        CancellationToken cancellationToken = default)
    {
        var exists = await _productRepository.ExistsBySkuAsync(sku, cancellationToken);

        if (exists && sku != currentSku)
        {
            throw new AppException(
                "SKU already exists.",
                StatusCodes.Status409Conflict);
        }
    }

    private async Task EnsureValidCategoryAsync(
        Guid categoryId,
        CancellationToken cancellationToken = default)
    {
        var exists = await _productRepository.CategoryExistsAsync(categoryId, cancellationToken);

        if (!exists)
        {
            throw new AppException(
                "Category is invalid or inactive.",
                StatusCodes.Status400BadRequest);
        }
    }

    private async Task EnsureValidUnitAsync(
        Guid unitId,
        CancellationToken cancellationToken = default)
    {
        var exists = await _productRepository.UnitExistsAsync(unitId, cancellationToken);

        if (!exists)
        {
            throw new AppException(
                "Unit is invalid or inactive.",
                StatusCodes.Status400BadRequest);
        }
    }

    private static string? NormalizeNullable(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static CreateProductRequest NormalizeRequest(CreateProductRequest request)
    {
        return new CreateProductRequest
        {
            Sku = request.Sku.Trim(),
            Name = request.Name.Trim(),
            Description = NormalizeNullable(request.Description),
            CategoryId = request.CategoryId,
            UnitId = request.UnitId,
            CostPrice = request.CostPrice,
            SellingPrice = request.SellingPrice,
            MinimumStock = request.MinimumStock
        };
    }

    private static UpdateProductRequest NormalizeRequest(UpdateProductRequest request)
    {
        return new UpdateProductRequest
        {
            Sku = request.Sku.Trim(),
            Name = request.Name.Trim(),
            Description = NormalizeNullable(request.Description),
            CategoryId = request.CategoryId,
            UnitId = request.UnitId,
            CostPrice = request.CostPrice,
            SellingPrice = request.SellingPrice,
            MinimumStock = request.MinimumStock,
            IsActive = request.IsActive
        };
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        return exception.InnerException is PostgresException postgresException
            && postgresException.SqlState == PostgresErrorCodes.UniqueViolation;
    }
}
