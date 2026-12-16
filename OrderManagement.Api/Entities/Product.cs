namespace OrderManagement.Api.Entities;

/// <summary>
/// Represents a product available for ordering.
/// </summary>
public class Product
{
    /// <summary>
    /// Gets or sets the unique product identifier.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the product name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the available stock quantity.
    /// </summary>
    public int StockQuantity { get; set; }

    /// <summary>
    /// Gets or sets the product price.
    /// </summary>
    public decimal Price { get; set; }

    /// <summary>
    /// Gets or sets the collection of order items associated with this product.
    /// </summary>
    public List<OrderItem> OrderItems { get; set; } = [];
}