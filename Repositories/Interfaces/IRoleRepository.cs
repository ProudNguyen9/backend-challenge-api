using BackendChallenge.Api.Models.Entities;

namespace BackendChallenge.Api.Repositories.Interfaces;

public interface IRoleRepository
{
    Task<List<Role>> GetAllRoleAsync(CancellationToken cancellationToken = default);

    Task<List<User>> GetAllUsersWithRolesAsync(
        CancellationToken cancellationToken = default);

    Task<(List<User> Items, int TotalItems)> GetPagedUsersWithRolesAsync(
        string? search,
        int page,
        int limit,
        CancellationToken cancellationToken = default);

    Task<User?> GetUserWithRolesByIdAsNoTrackingAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<User?> GetUserWithRolesByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<Role?> GetRoleByNameAsync(
        string roleName,
        CancellationToken cancellationToken = default);

    Task<bool> UserHasRoleAsync(
        Guid userId,
        Guid roleId,
        CancellationToken cancellationToken = default);

    Task AddUserRoleAsync(
        UserRole userRole,
        CancellationToken cancellationToken = default);

    void RemoveUserRole(UserRole userRole);

    void RemoveUserRoles(IEnumerable<UserRole> userRoles);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
