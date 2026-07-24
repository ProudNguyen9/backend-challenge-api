namespace BackendChallenge.Api.Models.Dtos.Payments;
public class SalesOrderPaymentResponse
{
    public Guid Id { get; set; }
    public Guid SalesOrderId { get; set; }
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string? ReferenceNumber { get; set; }
    public string? Note { get; set; }
    public DateTimeOffset PaidAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
