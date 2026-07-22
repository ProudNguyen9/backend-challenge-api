using BackendChallenge.Api.Models.Constants;

namespace BackendChallenge.Api.Models.Entities;

public class SalesOrder
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string OrderNumber { get; set; } = string.Empty;

    public Guid CustomerId { get; set; }

    public Guid CreatedBy { get; set; }

    public string Status { get; set; } = OrderStatuses.Draft;

    public string PaymentStatus { get; set; } = PaymentStatuses.Unpaid;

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

    public Customer Customer { get; set; } = null!;

    public User Creator { get; set; } = null!;

    public ICollection<SalesOrderItem> Items { get; set; } = [];

    public ICollection<Payment> Payments { get; set; } = [];
}
