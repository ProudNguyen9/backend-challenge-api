namespace BackendChallenge.Api.Models.Dtos.Products;

public class UpdateProductRequest
{
    public string Sku { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public Guid CategoryId { get; set; }

    public Guid UnitId { get; set; }

    public decimal CostPrice { get; set; }

    public decimal SellingPrice { get; set; }

    public decimal MinimumStock { get; set; }

    public bool IsActive { get; set; } = true;
}
