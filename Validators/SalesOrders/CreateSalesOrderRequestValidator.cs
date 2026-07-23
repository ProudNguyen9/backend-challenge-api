using BackendChallenge.Api.Models.Dtos.SalesOrders;
using FluentValidation;

namespace BackendChallenge.Api.Validators.SalesOrders;

public class CreateSalesOrderRequestValidator : AbstractValidator<CreateSalesOrderRequest>
{
    public CreateSalesOrderRequestValidator()
    {
        RuleFor(x => x.CustomerId)
            .NotEmpty().WithMessage("Customer is required.");

        RuleFor(x => x.Note)
            .MaximumLength(500).WithMessage("Note must not exceed 500 characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.Note));

        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("Sales order must have at least one item.");

        RuleFor(x => x.Items)
            .Must(items => items
                .Select(item => item.ProductId)
                .Distinct()
                .Count() == items.Count)
            .WithMessage("Sales order must not contain duplicate products.")
            .When(x => x.Items is not null && x.Items.Count > 0);

        RuleForEach(x => x.Items)
            .SetValidator(new CreateSalesOrderItemRequestValidator());
    }
}
