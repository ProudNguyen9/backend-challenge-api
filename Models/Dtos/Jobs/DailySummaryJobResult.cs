namespace BackendChallenge.Api.Models.Dtos.Jobs;

public class DailySummaryJobResult
{
    public DateOnly SummaryDate { get; set; }

    public int TotalOrders { get; set; }

    public decimal TotalRevenue { get; set; }

    public int PaidOrders { get; set; }

    public int UnpaidOrders { get; set; }

    public int PartiallyPaidOrders { get; set; }

    public int LowStockProducts { get; set; }

    public DateTimeOffset ExecutedAt { get; set; }

    public string Status { get; set; } = string.Empty;

    public string? ErrorMessage { get; set; }
}
