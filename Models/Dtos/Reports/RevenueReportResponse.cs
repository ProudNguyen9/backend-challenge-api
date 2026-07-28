namespace BackendChallenge.Api.Models.Dtos.Reports;

public class RevenueReportResponse
{
    public DateTimeOffset? FromDate { get; set; }

    public DateTimeOffset? ToDate { get; set; }

    public string RevenueBasis { get; set; } = "CONFIRMED_SALES_ORDERS";

    public string Description { get; set; } = "Revenue is calculated from confirmed sales orders and their collected payments.";

    public int ConfirmedOrders { get; set; }

    public int PaidOrders { get; set; }

    public int PartiallyPaidOrders { get; set; }

    public int UnpaidOrders { get; set; }

    public decimal ConfirmedOrderRevenue { get; set; }

    public decimal CollectedRevenue { get; set; }

    public decimal OutstandingRevenue { get; set; }

    public decimal AverageConfirmedOrderValue { get; set; }
}
