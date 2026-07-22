using BackendChallenge.Api.Models.Dtos.Units;
using BackendChallenge.Api.Models.Responses;

namespace BackendChallenge.Api.Services.Interfaces;

public interface IUnitService
{
    Task<UnitResponse> CreateAsync(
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
        UpdateUnitRequest request,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
