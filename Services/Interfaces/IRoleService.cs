using BackendChallenge.Api.Models.Dtos.Auth;
using BackendChallenge.Api.Models.Dtos.Roles;



namespace BackendChallenge.Api.Services.Interfaces;

public interface IRoleService
{
    Task<List<RoleResponse>> GetAllRoleAsync(
        CancellationToken cancellationToken = default);

    Task<UserProfileResponse> AssignRoleAsync(
        Guid userId,
        AssignRoleRequest request,
        CancellationToken cancellationToken = default);
}
