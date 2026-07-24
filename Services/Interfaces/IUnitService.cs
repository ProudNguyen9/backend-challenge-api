using BackendChallenge.Api.Models.Dtos.Units;
using BackendChallenge.Api.Models.Responses;

namespace BackendChallenge.Api.Services.Interfaces;

public interface IUnitService
{
    Task<UnitResponse> CreateAsync(
        Guid? userId,
        CreateUnitRequest request,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<UnitResponse>> GetAllAsync(
        UnitQueryRequest request,
        CancellationToken cancellationToken = default);

    Task<UnitResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<UnitResponse?> UpdateAsync(
        Guid id,
        Guid? userId,
        UpdateUnitRequest request,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        Guid id,
        Guid? userId,
        CancellationToken cancellationToken = default);
}
