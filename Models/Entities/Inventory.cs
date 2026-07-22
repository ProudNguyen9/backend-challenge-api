namespace BackendChallenge.Api.Models.Entities;

public class Inventory
{
    public Guid ProductId { get; set; }

    public decimal Quantity { get; set; }

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public Product Product { get; set; } = null!;
}
