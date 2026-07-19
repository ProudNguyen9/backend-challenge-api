namespace BackendChallenge.Api.Models.Dtos.SalesOrders;

public class SalesOrderResponse
{
    public Guid Id { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public Guid CustomerId { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public Guid CreatedBy { get; set; }

    public string Status { get; set; } = string.Empty;

    public string PaymentStatus { get; set; } = string.Empty;

    public DateTimeOffset OrderDate { get; set; }

    public decimal TotalAmount { get; set; }

    public string? Note { get; set; }

    public DateTimeOffset? ConfirmedAt { get; set; }

    public DateTimeOffset? CancelledAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public List<SalesOrderItemResponse> Items { get; set; } = [];
}
