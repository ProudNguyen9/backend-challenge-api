using BackendChallenge.Api.Models.Constants;
using BackendChallenge.Api.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace BackendChallenge.Api.Data;

public class AppDbContext : DbContext
{
    private static readonly Guid AdminUserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly DateTimeOffset SeedCreatedAt = new(2026, 7, 23, 0, 0, 0, TimeSpan.Zero);

    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();

    public DbSet<Role> Roles => Set<Role>();

    public DbSet<UserRole> UserRoles => Set<UserRole>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<Supplier> Suppliers => Set<Supplier>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Unit> Units => Set<Unit>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<Inventory> Inventory => Set<Inventory>();

    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();

    public DbSet<PurchaseOrderItem> PurchaseOrderItems => Set<PurchaseOrderItem>();

    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();

    public DbSet<SalesOrderItem> SalesOrderItems => Set<SalesOrderItem>();

    public DbSet<Payment> Payments => Set<Payment>();

    public DbSet<StockTransaction> StockTransactions => Set<StockTransaction>();

    public DbSet<DailySummary> DailySummaries => Set<DailySummary>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // User
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Email).IsUnique();

            entity.Property(x => x.Email).HasMaxLength(255).IsRequired();
            entity.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
            entity.Property(x => x.FullName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Phone).HasMaxLength(30);
        });

        // Role
        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Name).IsUnique();

            entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(255);
        });

        // UserRole (many-to-many)
        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.HasKey(x => new { x.UserId, x.RoleId });

            entity.HasOne(x => x.User)
                .WithMany(x => x.UserRoles)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Role)
                .WithMany(x => x.UserRoles)
                .HasForeignKey(x => x.RoleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // RefreshToken
        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.TokenHash).IsUnique();
            entity.HasIndex(x => x.UserId);
            entity.HasIndex(x => x.ExpiresAt);

            entity.Property(x => x.TokenHash).HasMaxLength(128).IsRequired();
            entity.Property(x => x.ReplacedByTokenHash).HasMaxLength(128);
            entity.Property(x => x.RevokeReason).HasMaxLength(255);

            entity.HasOne(x => x.User)
                .WithMany(x => x.RefreshTokens)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Customer
        modelBuilder.Entity<Customer>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Name);
            entity.HasIndex(x => x.Code)
                .IsUnique()
                .HasFilter("\"IsDeleted\" = false");
            entity.HasIndex(x => x.Phone)
                .IsUnique()
                .HasFilter("\"Phone\" IS NOT NULL AND \"IsDeleted\" = false");
            entity.HasIndex(x => x.Email)
                .IsUnique()
                .HasFilter("\"Email\" IS NOT NULL AND \"IsDeleted\" = false");

            entity.Property(x => x.Code).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(255);
            entity.Property(x => x.Phone).HasMaxLength(30);
            entity.Property(x => x.Address).HasMaxLength(500);
        });

        // Supplier
        modelBuilder.Entity<Supplier>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Code)
                .IsUnique()
                .HasFilter("\"IsDeleted\" = false");
            entity.HasIndex(x => x.Phone)
                .IsUnique()
                .HasFilter("\"Phone\" IS NOT NULL AND \"IsDeleted\" = false");
            entity.HasIndex(x => x.Email)
                .IsUnique()
                .HasFilter("\"Email\" IS NOT NULL AND \"IsDeleted\" = false");

            entity.Property(x => x.Code).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(255);
            entity.Property(x => x.Phone).HasMaxLength(30);
            entity.Property(x => x.Address).HasMaxLength(500);
        });

        // Category
        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Name).IsUnique();

            entity.Property(x => x.Name).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(255);
        });

        // Unit
        modelBuilder.Entity<Unit>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Name).IsUnique();

            entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Symbol).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(255);
        });

        // Product
        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Sku).IsUnique();
            entity.HasIndex(x => x.CategoryId);
            entity.HasIndex(x => x.UnitId);
            entity.HasIndex(x => x.Name);

            entity.Property(x => x.Sku).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(500);
            entity.Property(x => x.CostPrice).HasPrecision(18, 2);
            entity.Property(x => x.SellingPrice).HasPrecision(18, 2);
            entity.Property(x => x.MinimumStock).HasPrecision(18, 2);

            entity.HasOne(x => x.Category)
                .WithMany(x => x.Products)
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Unit)
                .WithMany(x => x.Products)
                .HasForeignKey(x => x.UnitId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Inventory)
                .WithOne(x => x.Product)
                .HasForeignKey<Inventory>(x => x.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Inventory
        modelBuilder.Entity<Inventory>(entity =>
        {
            entity.HasKey(x => x.ProductId);

            entity.Property(x => x.Quantity).HasPrecision(18, 2);
        });

        // PurchaseOrder
        modelBuilder.Entity<PurchaseOrder>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.OrderNumber).IsUnique();
            entity.HasIndex(x => x.SupplierId);
            entity.HasIndex(x => x.CreatedBy);
            entity.HasIndex(x => x.Status);
            entity.HasIndex(x => x.OrderDate);
            entity.ToTable(x => x.HasCheckConstraint(
                "CK_PurchaseOrders_Status",
                BuildInConstraintSql("Status", OrderStatuses.All)));

            entity.Property(x => x.OrderNumber).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(30).IsRequired();
            entity.Property(x => x.TotalAmount).HasPrecision(18, 2);
            entity.Property(x => x.Note).HasMaxLength(500);

            entity.HasOne(x => x.Supplier)
                .WithMany(x => x.PurchaseOrders)
                .HasForeignKey(x => x.SupplierId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Creator)
                .WithMany(x => x.PurchaseOrders)
                .HasForeignKey(x => x.CreatedBy)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // PurchaseOrderItem
        modelBuilder.Entity<PurchaseOrderItem>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.PurchaseOrderId);
            entity.HasIndex(x => x.ProductId);

            entity.Property(x => x.Quantity).HasPrecision(18, 2);
            entity.Property(x => x.UnitPrice).HasPrecision(18, 2);
            entity.Property(x => x.LineTotal).HasPrecision(18, 2);

            entity.HasOne(x => x.PurchaseOrder)
                .WithMany(x => x.Items)
                .HasForeignKey(x => x.PurchaseOrderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Product)
                .WithMany(x => x.PurchaseOrderItems)
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // SalesOrder
        modelBuilder.Entity<SalesOrder>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.OrderNumber).IsUnique();
            entity.HasIndex(x => x.CustomerId);
            entity.HasIndex(x => x.CreatedBy);
            entity.HasIndex(x => x.Status);
            entity.HasIndex(x => x.OrderDate);
            entity.ToTable(x =>
            {
                x.HasCheckConstraint(
                    "CK_SalesOrders_Status",
                    BuildInConstraintSql("Status", OrderStatuses.All));
                x.HasCheckConstraint(
                    "CK_SalesOrders_PaymentStatus",
                    BuildInConstraintSql("PaymentStatus", PaymentStatuses.All));
            });

            entity.Property(x => x.OrderNumber).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(30).IsRequired();
            entity.Property(x => x.PaymentStatus).HasMaxLength(30).IsRequired();
            entity.Property(x => x.TotalAmount).HasPrecision(18, 2);
            entity.Property(x => x.Note).HasMaxLength(500);

            entity.HasOne(x => x.Customer)
                .WithMany(x => x.SalesOrders)
                .HasForeignKey(x => x.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Creator)
                .WithMany(x => x.SalesOrders)
                .HasForeignKey(x => x.CreatedBy)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // SalesOrderItem
        modelBuilder.Entity<SalesOrderItem>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.SalesOrderId);
            entity.HasIndex(x => x.ProductId);

            entity.Property(x => x.Quantity).HasPrecision(18, 2);
            entity.Property(x => x.UnitPrice).HasPrecision(18, 2);
            entity.Property(x => x.LineTotal).HasPrecision(18, 2);

            entity.HasOne(x => x.SalesOrder)
                .WithMany(x => x.Items)
                .HasForeignKey(x => x.SalesOrderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Product)
                .WithMany(x => x.SalesOrderItems)
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Payment
        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.SalesOrderId);
            entity.HasIndex(x => x.PurchaseOrderId);
            entity.HasIndex(x => x.CreatedBy);
            entity.ToTable(x => x.HasCheckConstraint(
                "CK_Payments_PaymentMethod",
                BuildInConstraintSql("PaymentMethod", PaymentMethods.All)));

            entity.Property(x => x.Amount).HasPrecision(18, 2);
            entity.Property(x => x.PaymentMethod).HasMaxLength(50).IsRequired();
            entity.Property(x => x.ReferenceNumber).HasMaxLength(100);
            entity.Property(x => x.Note).HasMaxLength(500);

            entity.HasOne(x => x.Creator)
                .WithMany(x => x.Payments)
                .HasForeignKey(x => x.CreatedBy)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.SalesOrder)
                .WithMany(x => x.Payments)
                .HasForeignKey(x => x.SalesOrderId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.PurchaseOrder)
                .WithMany()
                .HasForeignKey(x => x.PurchaseOrderId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // StockTransaction
        modelBuilder.Entity<StockTransaction>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.ProductId);
            entity.HasIndex(x => x.CreatedBy);
            entity.ToTable(x => x.HasCheckConstraint(
                "CK_StockTransactions_TransactionType",
                BuildInConstraintSql("TransactionType", StockTransactionTypes.All)));

            entity.Property(x => x.TransactionType).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Quantity).HasPrecision(18, 2);
            entity.Property(x => x.QuantityBefore).HasPrecision(18, 2);
            entity.Property(x => x.QuantityAfter).HasPrecision(18, 2);
            entity.Property(x => x.ReferenceType).HasMaxLength(50);
            entity.Property(x => x.Reason).HasMaxLength(255).IsRequired();

            entity.HasOne(x => x.Product)
                .WithMany(x => x.StockTransactions)
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Creator)
                .WithMany(x => x.StockTransactions)
                .HasForeignKey(x => x.CreatedBy)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // DailySummary
        modelBuilder.Entity<DailySummary>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.SummaryDate).IsUnique();

            entity.Property(x => x.TotalRevenue).HasPrecision(18, 2);
            entity.Property(x => x.Status).HasMaxLength(30).IsRequired();
            entity.Property(x => x.ErrorMessage).HasMaxLength(1000);
        });

        SeedAuthenticationData(modelBuilder);
    }

    private static void SeedAuthenticationData(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Role>().HasData(
            new Role
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                Name = RoleNames.Admin,
                Description = "System administrator with full access.",
                CreatedAt = SeedCreatedAt
            },
            new Role
            {
                Id = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                Name = RoleNames.Manager,
                Description = "Manager role for order approval and reporting.",
                CreatedAt = SeedCreatedAt
            },
            new Role
            {
                Id = Guid.Parse("44444444-4444-4444-4444-444444444444"),
                Name = RoleNames.Staff,
                Description = "Staff role for sales order and inventory operations.",
                CreatedAt = SeedCreatedAt
            },
            new Role
            {
                Id = Guid.Parse("55555555-5555-5555-5555-555555555555"),
                Name = RoleNames.Accountant,
                Description = "Accountant role for payment and accounting operations.",
                CreatedAt = SeedCreatedAt
            });

        modelBuilder.Entity<User>().HasData(new User
        {
            Id = AdminUserId,
            Email = "admin@gmail.com",
            PasswordHash = "AQAAAAIAAYagAAAAEKGmWZdDzmS6Cjw+XBOAgJyHPZ4j/pelFVKarwEfxDlZcY4FrG20Xc5YiCGr/RTgXA==",
            FullName = "nguyen van admin",
            Phone = "0398434009",
            IsActive = true,
            CreatedAt = SeedCreatedAt
        });

        modelBuilder.Entity<UserRole>().HasData(new UserRole
        {
            UserId = AdminUserId,
            RoleId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            AssignedAt = SeedCreatedAt
        });
    }

    private static string BuildInConstraintSql(string columnName, IReadOnlyCollection<string> allowedValues)
    {
        var values = string.Join(", ", allowedValues.Select(value => $"'{value.Replace("'", "''")}'"));

        return $"\"{columnName}\" IN ({values})";
    }

}
