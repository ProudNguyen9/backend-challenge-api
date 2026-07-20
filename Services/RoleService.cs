using BackendChallenge.Api.Exceptions;
using BackendChallenge.Api.Models.DTOs.Auth;
using BackendChallenge.Api.Models.Dtos.Roles;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Repositories.Interfaces;
using BackendChallenge.Api.Services.Interfaces;
using BackendChallenge.Api.Models.DTOs.Roles;

namespace BackendChallenge.Api.Services;

public class RoleService : IRoleService
{
    private readonly IRoleRepository _roleRepository;

    public RoleService(IRoleRepository roleRepository)
    {
        _roleRepository = roleRepository;
    }

    public async Task<List<RoleResponse>> GetAllRoleAsync(
        CancellationToken cancellationToken = default)
    {
        var roles = await _roleRepository.GetAllRoleAsync(cancellationToken);

        return roles.Select(role => new RoleResponse
        {
            Id = role.Id,
            Name = role.Name,
            Description = role.Description,
            CreatedAt = role.CreatedAt
        }).ToList();
    }

    public async Task<UserProfileResponse> AssignRoleAsync(
        Guid userId,
        AssignRoleRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedRoleName = request.RoleName.Trim().ToUpperInvariant();

        var allowedRoles = new[]
        {
            "ADMIN",
            "STAFF",
            "ACCOUNTANT",
            "MANAGER"
        };

        if (!allowedRoles.Contains(normalizedRoleName))
        {
            throw new AppException(
                "Invalid role.",
                StatusCodes.Status400BadRequest);
        }

        var user = await _roleRepository.GetUserWithRolesByIdAsync(
            userId,
            cancellationToken);

        if (user is null)
        {
            throw new AppException(
                "User was not found.",
                StatusCodes.Status404NotFound);
        }

        var role = await _roleRepository.GetRoleByNameAsync(
            normalizedRoleName,
            cancellationToken);

        if (role is null)
        {
            throw new AppException(
                "Role was not found.",
                StatusCodes.Status404NotFound);
        }

        var userHasRole = await _roleRepository.UserHasRoleAsync(
            userId,
            role.Id,
            cancellationToken);

        if (userHasRole)
        {
            throw new AppException(
                "User already has this role.",
                StatusCodes.Status409Conflict);
        }

        await _roleRepository.AddUserRoleAsync(
            new UserRole
            {
                UserId = userId,
                RoleId = role.Id,
                AssignedAt = DateTimeOffset.UtcNow
            },
            cancellationToken);

        await _roleRepository.SaveChangesAsync(cancellationToken);

        user.UserRoles.Add(new UserRole
        {
            UserId = userId,
            RoleId = role.Id,
            Role = role,
            User = user,
            AssignedAt = DateTimeOffset.UtcNow
        });

        return new UserProfileResponse
        {
            Id = user.Id,
            Email = user.Email,
            FullName = user.FullName,
            Phone = user.Phone,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            Roles = user.UserRoles
                .Select(userRole => userRole.Role.Name)
                .Where(roleName => !string.IsNullOrWhiteSpace(roleName))
                .Distinct()
                .ToList()
        };
    }
}
