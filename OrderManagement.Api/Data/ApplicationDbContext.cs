using Microsoft.EntityFrameworkCore;


using OrderManagement.Api.Entities;


/// <summary>
/// Represents the Entity Framework database context for the order management system.
/// </summary>
public class ApplicationDbContext : DbContext
{
    /// <summary>
    /// Initializes a new instance of the database context.
    /// </summary>
    /// <param name="options">The database context configuration options.</param>
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    /// <summary>
    /// Gets or sets the products in the database.
    /// </summary>
    public DbSet<Product> Products { get; set; }

    /// <summary>
    /// Gets or sets the orders in the database.
    /// </summary>
    public DbSet<Order> Orders { get; set; }

    /// <summary>
    /// Gets or sets the order items in the database.
    /// </summary>
    public DbSet<OrderItem> OrderItems { get; set; }

    /// <summary>
    /// Gets or sets the idempotency records in the database.
    /// </summary>
    public DbSet<IdempotencyRecord> IdempotencyRecords { get; set; }

    /// <summary>
    /// Configures the entity relationships and database schema.
    /// </summary>
    /// <param name="modelBuilder">The model builder used to configure entities.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Product>(entity =>
        {
            entity.Property(p => p.Name)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(p => p.Price)
                .HasPrecision(18, 2);

            entity.ToTable(table =>
                table.HasCheckConstraint(
                    "CK_Products_StockQuantity",
                    "[StockQuantity] >= 0"));
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.Property(o => o.Status).IsRequired();

            entity.Property(o => o.ShippingAddress)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(o => o.TotalAmount)
                .HasPrecision(18, 2);

            entity.Property(o => o.RowVersion)
                .IsRowVersion();
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.Property(i => i.UnitPrice)
                .HasPrecision(18, 2);

            entity.HasOne(i => i.Order)
                .WithMany(o => o.Items)
                .HasForeignKey(i => i.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(i => i.Product)
                .WithMany(p => p.OrderItems)
                .HasForeignKey(i => i.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<IdempotencyRecord>(entity =>
        {
            entity.HasIndex(i => new
            {
                i.Operation,
                i.IdempotencyKey
            }).IsUnique();

            entity.Property(i => i.Operation)
                .IsRequired();

            entity.Property(i => i.IdempotencyKey)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(i => i.RequestHash)
                .HasMaxLength(64)
                .IsRequired();

            entity.HasOne(i => i.Order)
                .WithMany()
                .HasForeignKey(i => i.OrderId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}