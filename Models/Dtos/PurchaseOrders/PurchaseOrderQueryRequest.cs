namespace BackendChallenge.Api.Models.Dtos.PurchaseOrders;

public class PurchaseOrderQueryRequest
{
    public string? Status { get; set; }
    public DateTimeOffset? FromDate { get; set; }
    public DateTimeOffset? ToDate { get; set; }
    public int Page { get; set; } = 1;
    public int Limit { get; set; } = 10;
}
