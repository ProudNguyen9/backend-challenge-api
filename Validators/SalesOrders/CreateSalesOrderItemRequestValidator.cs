using BackendChallenge.Api.Models.Dtos.SalesOrders;
using FluentValidation;

namespace BackendChallenge.Api.Validators.SalesOrders;

public class CreateSalesOrderItemRequestValidator : AbstractValidator<CreateSalesOrderItemRequest>
{
    public CreateSalesOrderItemRequestValidator()
    {
        RuleFor(x => x.ProductId)
            .NotEmpty().WithMessage("Product is required.");

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Quantity must be greater than 0.");
    }
}
