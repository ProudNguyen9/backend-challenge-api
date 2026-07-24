using BackendChallenge.Api.Models.Constants;
using BackendChallenge.Api.Models.Dtos.Roles;
using FluentValidation;

namespace BackendChallenge.Api.Validators.Roles;

public class AssignRoleRequestValidator : AbstractValidator<AssignRoleRequest>
{
    public AssignRoleRequestValidator()
    {
        RuleFor(x => x.RoleName)
            .NotEmpty()
            .WithMessage("Role name is required.")
            .Must(roleName => RoleNames.All.Contains(
                roleName.Trim().ToUpperInvariant()))
            .WithMessage("Invalid role.");
    }
}
