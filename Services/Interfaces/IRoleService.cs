using BackendChallenge.Api.Models.Dtos.Auth;
using BackendChallenge.Api.Models.Dtos.Roles;
using BackendChallenge.Api.Models.Responses;



namespace BackendChallenge.Api.Services.Interfaces;

public interface IRoleService
{
    Task<List<RoleResponse>> GetAllRoleAsync(
        CancellationToken cancellationToken = default);

    Task<PagedResponse<UserProfileResponse>> GetAllUsersAsync(
        UserQueryRequest request,
        CancellationToken cancellationToken = default);

    Task<UserProfileResponse> GetUserByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<UserProfileResponse> AssignRoleAsync(
        Guid userId,
        AssignRoleRequest request,
        CancellationToken cancellationToken = default);

    Task<UserProfileResponse> RemoveRoleAsync(
        Guid userId,
        AssignRoleRequest request,
        CancellationToken cancellationToken = default);

    Task<UserProfileResponse> ReplaceRoleAsync(
        Guid userId,
        AssignRoleRequest request,
        CancellationToken cancellationToken = default);
}
