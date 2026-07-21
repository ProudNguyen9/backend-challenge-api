using BackendChallenge.Api.Models.Dtos.Categories;
using FluentValidation;

namespace BackendChallenge.Api.Validators.Categories;

public class UpdateCategoryRequestValidator : AbstractValidator<UpdateCategoryRequest>
{
    public UpdateCategoryRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Category name is required.")
            .MaximumLength(150).WithMessage("Category name must not exceed 150 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(255).WithMessage("Description must not exceed 255 characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.Description));
    }
}
