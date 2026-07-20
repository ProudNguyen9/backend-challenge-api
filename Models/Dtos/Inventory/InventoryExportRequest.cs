namespace BackendChallenge.Api.Models.Dtos.Inventory;

public class InventoryExportRequest
{
    public Guid ProductId { get; set; }
    public decimal Quantity { get; set; }
    public string Reason { get; set; } = string.Empty;
}
