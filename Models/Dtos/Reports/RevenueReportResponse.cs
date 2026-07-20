namespace BackendChallenge.Api.Models.Dtos.Reports;

public class RevenueReportResponse
{
    public DateTimeOffset? FromDate { get; set; }

    public DateTimeOffset? ToDate { get; set; }

    public decimal TotalRevenue { get; set; }

    public int TotalOrders { get; set; }

    public decimal AverageOrderValue { get; set; }
}
