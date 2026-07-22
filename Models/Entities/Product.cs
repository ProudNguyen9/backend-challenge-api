namespace BackendChallenge.Api.Models.Entities;

public class Product
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Sku { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public Guid CategoryId { get; set; }

    public Guid UnitId { get; set; }

    public decimal CostPrice { get; set; }

    public decimal SellingPrice { get; set; }

    public decimal MinimumStock { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsDeleted { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public Guid? CreatedBy { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public Guid? DeletedBy { get; set; }

    public Category Category { get; set; } = null!;

    public Unit Unit { get; set; } = null!;

    public Inventory? Inventory { get; set; }

    public ICollection<PurchaseOrderItem> PurchaseOrderItems { get; set; } = [];

    public ICollection<SalesOrderItem> SalesOrderItems { get; set; } = [];

    public ICollection<StockTransaction> StockTransactions { get; set; } = [];
}
