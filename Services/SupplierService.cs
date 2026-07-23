using AutoMapper;
using BackendChallenge.Api.Exceptions;
using BackendChallenge.Api.Models.Dtos.Suppliers;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Models.Responses;
using BackendChallenge.Api.Repositories.Interfaces;
using BackendChallenge.Api.Services.Interfaces;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BackendChallenge.Api.Services;

public class SupplierService : ISupplierService
{
    private readonly ISupplierRepository _supplierRepository;
    private readonly IMapper _mapper;
    private readonly IValidator<CreateSupplierRequest> _createValidator;
    private readonly IValidator<UpdateSupplierRequest> _updateValidator;
    private readonly ILogger<SupplierService> _logger;

    public SupplierService(
        ISupplierRepository supplierRepository,
        IMapper mapper,
        IValidator<CreateSupplierRequest> createValidator,
        IValidator<UpdateSupplierRequest> updateValidator,
        ILogger<SupplierService> logger)
    {
        _supplierRepository = supplierRepository;
        _mapper = mapper;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _logger = logger;
    }

    public async Task<SupplierResponse> CreateAsync(
        Guid? userId,
        CreateSupplierRequest request,
        CancellationToken cancellationToken = default)
    {
        await _createValidator.ValidateAndThrowAsync(request, cancellationToken);

        var normalizedRequest = NormalizeRequest(request);

        await EnsureUniqueCodeAsync(normalizedRequest.Code, cancellationToken: cancellationToken);
        await EnsureUniquePhoneAsync(normalizedRequest.Phone, cancellationToken: cancellationToken);
        await EnsureUniqueEmailAsync(normalizedRequest.Email, cancellationToken: cancellationToken);

        var supplier = _mapper.Map<Supplier>(normalizedRequest);
        supplier.IsActive = true;
        supplier.CreatedAt = DateTimeOffset.UtcNow;
        supplier.CreatedBy = userId;

        Supplier createdSupplier;

        try
        {
            createdSupplier = await _supplierRepository.AddAsync(
                supplier,
                cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            throw new AppException(
                "Supplier code, phone or email already exists.",
                StatusCodes.Status409Conflict);
        }

        _logger.LogInformation(
            "Supplier {SupplierId} created by user {UserId} with code {SupplierCode}.",
            createdSupplier.Id,
            userId,
            createdSupplier.Code);

        return _mapper.Map<SupplierResponse>(createdSupplier);
    }

    public async Task<PagedResponse<SupplierResponse>> GetAllAsync(
        SupplierQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var limit = request.Limit < 1 ? 10 : Math.Min(request.Limit, 100);

        var (suppliers, totalItems) = await _supplierRepository.GetPagedAsync(
            request.Search,
            page,
            limit,
            cancellationToken);

        var items = _mapper.Map<List<SupplierResponse>>(suppliers);
        var totalPages = (int)Math.Ceiling(totalItems / (double)limit);

        return new PagedResponse<SupplierResponse>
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

    public async Task<SupplierResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var supplier = await _supplierRepository.GetByIdAsync(id, cancellationToken);

        return supplier is null
            ? null
            : _mapper.Map<SupplierResponse>(supplier);
    }

    public async Task<SupplierResponse?> UpdateAsync(
        Guid id,
        Guid? userId,
        UpdateSupplierRequest request,
        CancellationToken cancellationToken = default)
    {
        await _updateValidator.ValidateAndThrowAsync(request, cancellationToken);

        var supplier = await _supplierRepository.GetByIdAsync(id, cancellationToken);
        if (supplier is null)
        {
            return null;
        }

        var normalizedRequest = NormalizeRequest(request);

        await EnsureUniqueCodeAsync(
            normalizedRequest.Code,
            supplier.Code,
            cancellationToken);
        await EnsureUniquePhoneAsync(
            normalizedRequest.Phone,
            supplier.Phone,
            cancellationToken);
        await EnsureUniqueEmailAsync(
            normalizedRequest.Email,
            supplier.Email,
            cancellationToken);

        _mapper.Map(normalizedRequest, supplier);
        supplier.UpdatedAt = DateTimeOffset.UtcNow;
        supplier.UpdatedBy = userId;

        try
        {
            await _supplierRepository.UpdateAsync(supplier, cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            throw new AppException(
                "Supplier code, phone or email already exists.",
                StatusCodes.Status409Conflict);
        }

        _logger.LogInformation(
            "Supplier {SupplierId} updated by user {UserId}.",
            supplier.Id,
            userId);

        return _mapper.Map<SupplierResponse>(supplier);
    }

    public async Task<bool> DeleteAsync(
        Guid id,
        Guid? userId,
        CancellationToken cancellationToken = default)
    {
        var supplier = await _supplierRepository.GetByIdAsync(id, cancellationToken);
        if (supplier is null)
        {
            return false;
        }

        var hasOrders = await _supplierRepository.HasPurchaseOrdersAsync(
            id,
            cancellationToken);

        if (hasOrders)
        {
            throw new AppException(
                "Cannot delete supplier because it has related purchase orders.",
                StatusCodes.Status409Conflict);
        }

        supplier.DeletedBy = userId;
        await _supplierRepository.DeleteAsync(supplier, cancellationToken);

        _logger.LogInformation(
            "Supplier {SupplierId} deleted by user {UserId}.",
            supplier.Id,
            userId);

        return true;
    }

    private async Task EnsureUniqueCodeAsync(
        string code,
        string? currentCode = null,
        CancellationToken cancellationToken = default)
    {
        var exists = await _supplierRepository.ExistsByCodeAsync(
            code,
            cancellationToken);

        if (exists && code != currentCode)
        {
            throw new AppException(
                "Supplier code already exists.",
                StatusCodes.Status409Conflict);
        }
    }

    private async Task EnsureUniquePhoneAsync(
        string? phone,
        string? currentPhone = null,
        CancellationToken cancellationToken = default)
    {
        if (phone is null)
        {
            return;
        }

        var exists = await _supplierRepository.ExistsByPhoneAsync(
            phone,
            cancellationToken);

        if (exists && phone != currentPhone)
        {
            throw new AppException(
                "Supplier phone already exists.",
                StatusCodes.Status409Conflict);
        }
    }

    private async Task EnsureUniqueEmailAsync(
        string? email,
        string? currentEmail = null,
        CancellationToken cancellationToken = default)
    {
        if (email is null)
        {
            return;
        }

        var exists = await _supplierRepository.ExistsByEmailAsync(
            email,
            cancellationToken);

        if (exists && email != currentEmail)
        {
            throw new AppException(
                "Supplier email already exists.",
                StatusCodes.Status409Conflict);
        }
    }

    private static string? NormalizeNullable(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static CreateSupplierRequest NormalizeRequest(CreateSupplierRequest request)
    {
        return new CreateSupplierRequest
        {
            Code = request.Code.Trim(),
            Name = request.Name.Trim(),
            Email = NormalizeNullable(request.Email),
            Phone = NormalizeNullable(request.Phone),
            Address = NormalizeNullable(request.Address)
        };
    }

    private static UpdateSupplierRequest NormalizeRequest(UpdateSupplierRequest request)
    {
        return new UpdateSupplierRequest
        {
            Code = request.Code.Trim(),
            Name = request.Name.Trim(),
            Email = NormalizeNullable(request.Email),
            Phone = NormalizeNullable(request.Phone),
            Address = NormalizeNullable(request.Address),
            IsActive = request.IsActive
        };
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        return exception.InnerException is PostgresException postgresException
            && postgresException.SqlState == PostgresErrorCodes.UniqueViolation;
    }
}
