namespace OrderManagement.Api.Entities;

/// <summary>
/// Represents an individual product item within an order.
/// </summary>
public class OrderItem
{
    /// <summary>
    /// Gets or sets the unique order item identifier.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the associated order.
    /// </summary>
    public int OrderId { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the ordered product.
    /// </summary>
    public int ProductId { get; set; }

    /// <summary>
    /// Gets or sets the quantity of the product ordered.
    /// </summary>
    public int Quantity { get; set; }

    /// <summary>
    /// Gets or sets the product unit price at the time of ordering.
    /// </summary>
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Gets or sets the associated order.
    /// </summary>
    public Order Order { get; set; } = null!;

    /// <summary>
    /// Gets or sets the associated product.
    /// </summary>
    public Product Product { get; set; } = null!;
}