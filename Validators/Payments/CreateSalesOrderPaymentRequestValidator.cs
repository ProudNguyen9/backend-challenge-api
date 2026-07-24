using BackendChallenge.Api.Models.Constants;
using BackendChallenge.Api.Models.Dtos.Payments;
using FluentValidation;

namespace BackendChallenge.Api.Validators.Payments;

public class CreateSalesOrderPaymentRequestValidator : AbstractValidator<CreateSalesOrderPaymentRequest>
{
    public CreateSalesOrderPaymentRequestValidator()
    {
        RuleFor(x => x.Amount)
            .GreaterThan(0)
            .WithMessage("Payment amount must be greater than 0.");

        RuleFor(x => x.PaymentMethod)
            .NotEmpty()
            .WithMessage("Payment method is required.")
            .MaximumLength(50)
            .WithMessage("Payment method must not exceed 50 characters.")
            .Must(x => PaymentMethods.All.Contains(x.Trim().ToUpperInvariant()))
            .WithMessage($"Payment method must be one of: {string.Join(", ", PaymentMethods.All)}.");

        RuleFor(x => x.ReferenceNumber)
            .MaximumLength(100)
            .WithMessage("Reference number must not exceed 100 characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.ReferenceNumber));

        RuleFor(x => x.Note)
            .MaximumLength(500)
            .WithMessage("Note must not exceed 500 characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.Note));
    }
}
