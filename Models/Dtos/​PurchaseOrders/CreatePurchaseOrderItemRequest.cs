namespace BackendChallenge.Api.Models.Dtos.PurchaseOrders;

public class CreatePurchaseOrderItemRequest
{
    public Guid ProductId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
