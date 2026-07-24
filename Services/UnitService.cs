using AutoMapper;
using BackendChallenge.Api.Exceptions;
using BackendChallenge.Api.Models.Dtos.Units;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Models.Responses;
using BackendChallenge.Api.Repositories.Interfaces;
using BackendChallenge.Api.Services.Interfaces;
using FluentValidation;

namespace BackendChallenge.Api.Services;

public class UnitService : IUnitService
{
    private readonly IUnitRepository _unitRepository;
    private readonly IMapper _mapper;
    private readonly IValidator<CreateUnitRequest> _createValidator;
    private readonly IValidator<UpdateUnitRequest> _updateValidator;

    public UnitService(
        IUnitRepository unitRepository,
        IMapper mapper,
        IValidator<CreateUnitRequest> createValidator,
        IValidator<UpdateUnitRequest> updateValidator)
    {
        _unitRepository = unitRepository;
        _mapper = mapper;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<UnitResponse> CreateAsync(
        Guid? userId,
        CreateUnitRequest request,
        CancellationToken cancellationToken = default)
    {
        await _createValidator.ValidateAndThrowAsync(request, cancellationToken);

        var normalizedRequest = NormalizeRequest(request);
        await EnsureUniqueNameAsync(normalizedRequest.Name, cancellationToken: cancellationToken);
        await EnsureUniqueSymbolAsync(normalizedRequest.Symbol, cancellationToken: cancellationToken);

        var unit = _mapper.Map<Unit>(normalizedRequest);
        unit.IsActive = true;
        unit.CreatedAt = DateTimeOffset.UtcNow;
        unit.CreatedBy = userId;

        var createdUnit = await _unitRepository.AddAsync(unit, cancellationToken);

        return _mapper.Map<UnitResponse>(createdUnit);
    }

    public async Task<PagedResponse<UnitResponse>> GetAllAsync(
        UnitQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var limit = request.Limit < 1 ? 10 : Math.Min(request.Limit, 100);

        var (units, totalItems) = await _unitRepository.GetPagedAsync(
            request.Search,
            page,
            limit,
            cancellationToken);

        var items = _mapper.Map<List<UnitResponse>>(units);
        var totalPages = (int)Math.Ceiling(totalItems / (double)limit);

        return new PagedResponse<UnitResponse>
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

    public async Task<UnitResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var unit = await _unitRepository.GetByIdAsync(id, cancellationToken);

        return unit is null
            ? null
            : _mapper.Map<UnitResponse>(unit);
    }

    public async Task<UnitResponse?> UpdateAsync(
        Guid id,
        Guid? userId,
        UpdateUnitRequest request,
        CancellationToken cancellationToken = default)
    {
        await _updateValidator.ValidateAndThrowAsync(request, cancellationToken);

        var unit = await _unitRepository.GetByIdAsync(id, cancellationToken);
        if (unit is null)
        {
            return null;
        }

        var normalizedRequest = NormalizeRequest(request);
        await EnsureUniqueNameAsync(
            normalizedRequest.Name,
            unit.Name,
            cancellationToken);
        await EnsureUniqueSymbolAsync(
            normalizedRequest.Symbol,
            unit.Symbol,
            cancellationToken);

        _mapper.Map(normalizedRequest, unit);
        unit.UpdatedAt = DateTimeOffset.UtcNow;
        unit.UpdatedBy = userId;

        await _unitRepository.UpdateAsync(unit, cancellationToken);

        return _mapper.Map<UnitResponse>(unit);
    }

    public async Task<bool> DeleteAsync(
        Guid id,
        Guid? userId,
        CancellationToken cancellationToken = default)
    {
        var unit = await _unitRepository.GetByIdAsync(id, cancellationToken);
        if (unit is null)
        {
            return false;
        }

        var hasProducts = await _unitRepository.HasProductsAsync(id, cancellationToken);
        if (hasProducts)
        {
            throw new AppException(
                "Cannot delete unit because it is being used by products.",
                StatusCodes.Status409Conflict);
        }

        unit.DeletedBy = userId;
        await _unitRepository.DeleteAsync(unit, cancellationToken);

        return true;
    }

    private async Task EnsureUniqueNameAsync(
        string name,
        string? currentName = null,
        CancellationToken cancellationToken = default)
    {
        var exists = await _unitRepository.ExistsByNameAsync(name, cancellationToken);

        if (exists && name != currentName)
        {
            throw new AppException(
                "Unit name already exists.",
                StatusCodes.Status409Conflict);
        }
    }

    private async Task EnsureUniqueSymbolAsync(
        string symbol,
        string? currentSymbol = null,
        CancellationToken cancellationToken = default)
    {
        var exists = await _unitRepository.ExistsBySymbolAsync(symbol, cancellationToken);

        if (exists && symbol != currentSymbol)
        {
            throw new AppException(
                "Unit symbol already exists.",
                StatusCodes.Status409Conflict);
        }
    }

    private static string? NormalizeNullable(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static CreateUnitRequest NormalizeRequest(CreateUnitRequest request)
    {
        return new CreateUnitRequest
        {
            Name = request.Name.Trim(),
            Symbol = request.Symbol.Trim(),
            Description = NormalizeNullable(request.Description)
        };
    }

    private static UpdateUnitRequest NormalizeRequest(UpdateUnitRequest request)
    {
        return new UpdateUnitRequest
        {
            Name = request.Name.Trim(),
            Symbol = request.Symbol.Trim(),
            Description = NormalizeNullable(request.Description),
            IsActive = request.IsActive
        };
    }
}
