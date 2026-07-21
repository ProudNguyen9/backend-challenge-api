using BackendChallenge.Api.Models.Dtos.PurchaseOrders;
using FluentValidation;

namespace BackendChallenge.Api.Validators.PurchaseOrders;

public class CreatePurchaseOrderRequestValidator : AbstractValidator<CreatePurchaseOrderRequest>
{
    public CreatePurchaseOrderRequestValidator()
    {
        RuleFor(x => x.SupplierId)
            .NotEmpty().WithMessage("Supplier is required.");

        RuleFor(x => x.Note)
            .MaximumLength(500).WithMessage("Note must not exceed 500 characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.Note));

        RuleFor(x => x.Items)
            .NotNull().WithMessage("Purchase order items are required.")
            .Must(items => items.Count > 0)
            .WithMessage("Purchase order must have at least one item.");

        RuleForEach(x => x.Items)
            .SetValidator(new CreatePurchaseOrderItemRequestValidator());
    }
}
