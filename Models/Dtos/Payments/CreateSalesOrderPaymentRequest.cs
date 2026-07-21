namespace BackendChallenge.Api.Models.Dtos.Payments;

public class CreateSalesOrderPaymentRequest
{
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string? ReferenceNumber { get; set; }
    public string? Note { get; set; }
}
