namespace BackendChallenge.Api.Models.Dtos.Inventory;

public class StockTransactionQueryRequest
{
    public Guid? ProductId { get; set; }

    public string? TransactionType { get; set; }

    public DateTimeOffset? FromDate { get; set; }

    public DateTimeOffset? ToDate { get; set; }

    public int Page { get; set; } = 1;

    public int Limit { get; set; } = 10;
}
