namespace BackendChallenge.Api.Models.Dtos.Inventory;

public class InventoryResponse
{
    public Guid ProductId { get; set; }
    public decimal Quantity { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
