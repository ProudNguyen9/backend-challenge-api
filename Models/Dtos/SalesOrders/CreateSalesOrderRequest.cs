namespace BackendChallenge.Api.Models.Dtos.SalesOrders;

public class CreateSalesOrderRequest
{
    public Guid CustomerId { get; set; }

    public string? Note { get; set; }

    public List<CreateSalesOrderItemRequest> Items { get; set; } = [];
}
