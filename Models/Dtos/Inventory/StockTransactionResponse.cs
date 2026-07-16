namespace BackendChallenge.Api.Models.Dtos.Inventory;

public class StockTransactionResponse
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string TransactionType { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal QuantityBefore { get; set; }
    public decimal QuantityAfter { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}
