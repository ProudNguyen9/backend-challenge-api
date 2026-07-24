using BackendChallenge.Api.Models.Dtos.PurchaseOrders;
using BackendChallenge.Api.Validators.PurchaseOrders;
using FluentValidation;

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

        RuleFor(x => x.Items)
            .Must(items => items
                .Select(item => item.ProductId)
                .Distinct()
                .Count() == items.Count)
            .WithMessage("Purchase order must not contain duplicate products.")
            .When(x => x.Items is not null && x.Items.Count > 0);

        RuleForEach(x => x.Items)
            .SetValidator(new CreatePurchaseOrderItemRequestValidator());
    }
}
