using BackendChallenge.Api.Models.Constants;

namespace BackendChallenge.Api.Models.Entities;

public class DailySummary
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public DateOnly SummaryDate { get; set; }

    public int TotalOrders { get; set; }

    public decimal TotalRevenue { get; set; }

    public int PaidOrders { get; set; }

    public int UnpaidOrders { get; set; }

    public int PartiallyPaidOrders { get; set; }

    public int LowStockProducts { get; set; }

    public DateTimeOffset ExecutedAt { get; set; } = DateTimeOffset.UtcNow;

    public string Status { get; set; } = DailySummaryStatuses.Success;

    public string? ErrorMessage { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? UpdatedAt { get; set; }
}
