using BackendChallenge.Api.Data;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace BackendChallenge.Api.Repositories;

public class RoleRepository : IRoleRepository
{
    private readonly AppDbContext _dbContext;

    public RoleRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<Role>> GetAllRoleAsync(
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Roles
            .AsNoTracking()
            .OrderBy(role => role.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<List<User>> GetAllUsersWithRolesAsync(
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Users
            .AsNoTracking()
            .Include(user => user.UserRoles)
            .ThenInclude(userRole => userRole.Role)
            .OrderBy(user => user.Email)
            .ToListAsync(cancellationToken);
    }

    public async Task<(List<User> Items, int TotalItems)> GetPagedUsersWithRolesAsync(
        string? search,
        int page,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Users
            .AsNoTracking()
            .Include(user => user.UserRoles)
            .ThenInclude(userRole => userRole.Role)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalizedSearch = search.Trim().ToLowerInvariant();
            query = query.Where(user =>
                user.Email.ToLower().Contains(normalizedSearch)
                || user.FullName.ToLower().Contains(normalizedSearch)
                || (user.Phone != null && user.Phone.Contains(normalizedSearch)));
        }

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(user => user.Email)
            .Skip((page - 1) * limit)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return (items, totalItems);
    }

    public Task<User?> GetUserWithRolesByIdAsNoTrackingAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Users
            .AsNoTracking()
            .Include(user => user.UserRoles)
            .ThenInclude(userRole => userRole.Role)
            .SingleOrDefaultAsync(
                user => user.Id == userId,
                cancellationToken);
    }

    public Task<User?> GetUserWithRolesByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Users
            .Include(user => user.UserRoles)
            .ThenInclude(userRole => userRole.Role)
            .Include(user => user.RefreshTokens)
            .SingleOrDefaultAsync(
                user => user.Id == userId,
                cancellationToken);
    }

    public Task<Role?> GetRoleByNameAsync(
        string roleName,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Roles
            .SingleOrDefaultAsync(
                role => role.Name == roleName,
                cancellationToken);
    }

    public Task<bool> UserHasRoleAsync(
        Guid userId,
        Guid roleId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.UserRoles.AnyAsync(
            userRole => userRole.UserId == userId && userRole.RoleId == roleId,
            cancellationToken);
    }

    public async Task AddUserRoleAsync(
        UserRole userRole,
        CancellationToken cancellationToken = default)
    {
        await _dbContext.UserRoles.AddAsync(userRole, cancellationToken);
    }

    public void RemoveUserRole(UserRole userRole)
    {
        _dbContext.UserRoles.Remove(userRole);
    }

    public void RemoveUserRoles(IEnumerable<UserRole> userRoles)
    {
        _dbContext.UserRoles.RemoveRange(userRoles);
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
