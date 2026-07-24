namespace BackendChallenge.Api.Models.Dtos.SalesOrders;

public class CreateSalesOrderItemRequest
{
    public Guid ProductId { get; set; }

    public decimal Quantity { get; set; }
}
