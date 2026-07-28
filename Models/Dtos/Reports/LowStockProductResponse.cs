namespace BackendChallenge.Api.Models.Dtos.Reports;

public class LowStockProductResponse
{
     public Guid ProductId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public decimal CurrentStock { get; set; }
    public decimal MinimumStock { get; set; }
    public decimal Threshold { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
