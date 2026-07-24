using BackendChallenge.Api.Models.Dtos.Inventory;
using FluentValidation;

namespace BackendChallenge.Api.Validators.Inventory;

public class InventoryExportRequestValidator : AbstractValidator<InventoryExportRequest>
{
    public InventoryExportRequestValidator()
    {
        RuleFor(x => x.ProductId)
            .NotEmpty().WithMessage("Product is required.");

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Quantity must be greater than 0.");

        RuleFor(x => x.Reason)
            .MaximumLength(255).WithMessage("Reason must not exceed 255 characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.Reason));
    }
}
