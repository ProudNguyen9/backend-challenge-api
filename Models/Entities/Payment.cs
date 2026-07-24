namespace BackendChallenge.Api.Models.Entities;

public class Payment
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? SalesOrderId { get; set; }
    public Guid? PurchaseOrderId { get; set; }
    public Guid CreatedBy { get; set; }

    public decimal Amount { get; set; }

    public string PaymentMethod { get; set; } = string.Empty;

    public string? ReferenceNumber { get; set; }

    public string? Note { get; set; }

    public DateTimeOffset PaidAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public Guid? UpdatedBy { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public Guid? DeletedBy { get; set; }

    public SalesOrder? SalesOrder { get; set; }
    public PurchaseOrder? PurchaseOrder { get; set; }

    public User Creator { get; set; } = null!;
}
