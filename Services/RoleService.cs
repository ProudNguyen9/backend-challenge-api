using AutoMapper;
using BackendChallenge.Api.Exceptions;
using BackendChallenge.Api.Models.Entities;
using BackendChallenge.Api.Repositories.Interfaces;
using BackendChallenge.Api.Services.Interfaces;
using FluentValidation;
using BackendChallenge.Api.Models.Dtos.Roles;
using BackendChallenge.Api.Models.Dtos.Auth;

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
        await _roleRepository.SaveChangesAsync(cancellationToken);

        user.UserRoles.Add(userRole);

        return _mapper.Map<UserProfileResponse>(user);
    }
}
