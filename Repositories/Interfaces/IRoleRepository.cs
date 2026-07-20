using BackendChallenge.Api.Models.Entities;

namespace BackendChallenge.Api.Repositories.Interfaces;

public interface IRoleRepository
{
    Task<List<Role>> GetAllRoleAsync(CancellationToken cancellationToken = default);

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

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
