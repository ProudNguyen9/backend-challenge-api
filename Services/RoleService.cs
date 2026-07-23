using AutoMapper;
using BackendChallenge.Api.Exceptions;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Repositories.Interfaces;
using BackendChallenge.Api.Services.Interfaces;
using FluentValidation;
using BackendChallenge.Api.Models.Dtos.Roles;
using BackendChallenge.Api.Models.Dtos.Auth;
using BackendChallenge.Api.Models.Responses;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BackendChallenge.Api.Services;

public class RoleService : IRoleService
{
    private readonly IRoleRepository _roleRepository;
    private readonly IMapper _mapper;
    private readonly IValidator<AssignRoleRequest> _assignRoleValidator;

    public RoleService(
        IRoleRepository roleRepository,
        IMapper mapper,
        IValidator<AssignRoleRequest> assignRoleValidator)
    {
        _roleRepository = roleRepository;
        _mapper = mapper;
        _assignRoleValidator = assignRoleValidator;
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

    public async Task<PagedResponse<UserProfileResponse>> GetAllUsersAsync(
        UserQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        var page = request.Page < 1 ? 1 : request.Page;
        var limit = request.Limit < 1 ? 10 : Math.Min(request.Limit, 100);

        var (users, totalItems) = await _roleRepository.GetPagedUsersWithRolesAsync(
            request.Search,
            page,
            limit,
            cancellationToken);

        var totalPages = (int)Math.Ceiling(totalItems / (double)limit);

        return new PagedResponse<UserProfileResponse>
        {
            Items = users
            .Select(_mapper.Map<UserProfileResponse>)
            .ToList(),
            Page = page,
            Limit = limit,
            TotalItems = totalItems,
            TotalPages = totalPages,
            HasNextPage = page < totalPages,
            HasPreviousPage = page > 1
        };
    }

    public async Task<UserProfileResponse> GetUserByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _roleRepository.GetUserWithRolesByIdAsNoTrackingAsync(
            userId,
            cancellationToken);

        if (user is null)
        {
            throw new AppException(
                "User was not found.",
                StatusCodes.Status404NotFound);
        }

        return _mapper.Map<UserProfileResponse>(user);
    }

    public async Task<UserProfileResponse> AssignRoleAsync(
        Guid userId,
        AssignRoleRequest request,
        CancellationToken cancellationToken = default)
    {
        await _assignRoleValidator.ValidateAndThrowAsync(request, cancellationToken);

        var normalizedRoleName = request.RoleName.Trim().ToUpperInvariant();

        var user = await _roleRepository.GetUserWithRolesByIdAsync(userId, cancellationToken);

        if (user is null)
        {
            throw new AppException(
                "User was not found.",
                StatusCodes.Status404NotFound);
        }

        var role = await _roleRepository.GetRoleByNameAsync(normalizedRoleName, cancellationToken);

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

        var userRole = new UserRole
        {
            UserId = userId,
            RoleId = role.Id,
            Role = role,
            User = user,
            AssignedAt = DateTimeOffset.UtcNow
        };

        await _roleRepository.AddUserRoleAsync(userRole, cancellationToken);

        RevokeActiveRefreshTokens(user, "Role changed by admin.");

        try
        {
            await _roleRepository.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException postgresException
                  && postgresException.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new AppException(
                "User already has this role.",
                StatusCodes.Status409Conflict);
        }

        user.UserRoles.Add(userRole);

        return _mapper.Map<UserProfileResponse>(user);
    }

    public async Task<UserProfileResponse> RemoveRoleAsync(
        Guid userId,
        AssignRoleRequest request,
        CancellationToken cancellationToken = default)
    {
        await _assignRoleValidator.ValidateAndThrowAsync(request, cancellationToken);

        var normalizedRoleName = request.RoleName.Trim().ToUpperInvariant();

        var user = await _roleRepository.GetUserWithRolesByIdAsync(userId, cancellationToken);

        if (user is null)
        {
            throw new AppException(
                "User was not found.",
                StatusCodes.Status404NotFound);
        }

        var userRole = user.UserRoles
            .SingleOrDefault(item => item.Role.Name == normalizedRoleName);

        if (userRole is null)
        {
            throw new AppException(
                "User does not have this role.",
                StatusCodes.Status404NotFound);
        }

        _roleRepository.RemoveUserRole(userRole);
        RevokeActiveRefreshTokens(user, "Role changed by admin.");
        await _roleRepository.SaveChangesAsync(cancellationToken);

        user.UserRoles.Remove(userRole);

        return _mapper.Map<UserProfileResponse>(user);
    }

    public async Task<UserProfileResponse> ReplaceRoleAsync(
        Guid userId,
        AssignRoleRequest request,
        CancellationToken cancellationToken = default)
    {
        await _assignRoleValidator.ValidateAndThrowAsync(request, cancellationToken);

        var normalizedRoleName = request.RoleName.Trim().ToUpperInvariant();

        var user = await _roleRepository.GetUserWithRolesByIdAsync(userId, cancellationToken);

        if (user is null)
        {
            throw new AppException(
                "User was not found.",
                StatusCodes.Status404NotFound);
        }

        var role = await _roleRepository.GetRoleByNameAsync(normalizedRoleName, cancellationToken);

        if (role is null)
        {
            throw new AppException(
                "Role was not found.",
                StatusCodes.Status404NotFound);
        }

        var existingRoles = user.UserRoles.ToList();

        _roleRepository.RemoveUserRoles(existingRoles);

        var userRole = new UserRole
        {
            UserId = userId,
            RoleId = role.Id,
            Role = role,
            User = user,
            AssignedAt = DateTimeOffset.UtcNow
        };

        await _roleRepository.AddUserRoleAsync(userRole, cancellationToken);
        RevokeActiveRefreshTokens(user, "Role changed by admin.");
        await _roleRepository.SaveChangesAsync(cancellationToken);

        user.UserRoles.Clear();
        user.UserRoles.Add(userRole);

        return _mapper.Map<UserProfileResponse>(user);
    }

    private static void RevokeActiveRefreshTokens(User user, string reason)
    {
        var now = DateTimeOffset.UtcNow;

        foreach (var refreshToken in user.RefreshTokens.Where(token => token.IsActive))
        {
            refreshToken.RevokedAt = now;
            refreshToken.RevokeReason = reason;
        }
    }
}
