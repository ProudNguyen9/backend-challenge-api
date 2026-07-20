using BackendChallenge.Api.Models.Dtos.Roles;
using FluentValidation;

namespace BackendChallenge.Api.Validators.Roles;

public class AssignRoleRequestValidator : AbstractValidator<AssignRoleRequest>
{
    private static readonly string[] AllowedRoles =
    {
        "ADMIN",
        "STAFF",
        "ACCOUNTANT",
        "MANAGER"
    };

    public AssignRoleRequestValidator()
    {
        RuleFor(x => x.RoleName)
            .NotEmpty()
            .WithMessage("Role name is required.")
            .Must(roleName => AllowedRoles.Contains(
                roleName.Trim().ToUpperInvariant()))
            .WithMessage("Invalid role.");
    }
}
