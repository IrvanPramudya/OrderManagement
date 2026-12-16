using System.ComponentModel.DataAnnotations;

namespace OrderManagement.Api.DTOs.Orders;

/// <summary>
/// Represents an individual product item in an order creation request.
/// </summary>
public class CreateOrderItemRequest
{
    /// <summary>
    /// Gets or sets the product ID.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    /// <summary>
    /// Gets or sets the quantity of the product.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }
}