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
            .NotNull().WithMessage("Sales order items are required.")
            .Must(items => items.Count > 0)
            .WithMessage("Sales order must have at least one item.");

        RuleForEach(x => x.Items)
            .SetValidator(new CreateSalesOrderItemRequestValidator());
    }
}
