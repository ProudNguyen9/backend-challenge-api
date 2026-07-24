using BackendChallenge.Api.Models.Constants;

namespace BackendChallenge.Api.Models.Entities;

public class PurchaseOrder
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string OrderNumber { get; set; } = string.Empty;

    public Guid SupplierId { get; set; }

    public Guid CreatedBy { get; set; }

    public string Status { get; set; } = OrderStatuses.Draft;

    public DateTimeOffset OrderDate { get; set; } = DateTimeOffset.UtcNow;

    public decimal TotalAmount { get; set; }

    public string? Note { get; set; }

    public DateTimeOffset? ConfirmedAt { get; set; }

    public DateTimeOffset? CancelledAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public Guid? DeletedBy { get; set; }

    public Supplier Supplier { get; set; } = null!;

    public User Creator { get; set; } = null!;

    public ICollection<PurchaseOrderItem> Items { get; set; } = [];
}
