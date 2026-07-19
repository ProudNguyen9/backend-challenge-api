namespace BackendChallenge.Api.Models.Dtos.PurchaseOrders;

public class CreatePurchaseOrderRequest
{
    public Guid SupplierId { get; set; }
    public string? Note { get; set; }
    public List<CreatePurchaseOrderItemRequest> Items { get; set; } = [];
}
