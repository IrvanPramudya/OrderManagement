
using OrderManagement.Api.Utilities.Enum;

namespace OrderManagement.Api.DTOs.Orders;

/// <summary>
/// Represents the order information returned by the API.
/// </summary>
public class OrderResponse
{
    /// <summary>
    /// Gets or sets the order ID.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the customer ID.
    /// </summary>
    public int CustomerId { get; set; }

    /// <summary>
    /// Gets or sets the shipping address.
    /// </summary>
    public string ShippingAddress { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the current order status.
    /// </summary>
    public StatusOrder Status { get; set; } = StatusOrder.Pending;

    /// <summary>
    /// Gets or sets the total order amount.
    /// </summary>
    public decimal TotalAmount { get; set; }

    /// <summary>
    /// Gets or sets the order creation date and time.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the list of items included in the order.
    /// </summary>
    public List<OrderItemResponse> Items { get; set; } = [];
}

/// <summary>
/// Represents an individual item in an order response.
/// </summary>
public class OrderItemResponse
{
    /// <summary>
    /// Gets or sets the product ID.
    /// </summary>
    public int ProductId { get; set; }

    /// <summary>
    /// Gets or sets the product name.
    /// </summary>
    public string ProductName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the ordered quantity.
    /// </summary>
    public int Quantity { get; set; }

    /// <summary>
    /// Gets or sets the unit price.
    /// </summary>
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Gets or sets the subtotal for this item.
    /// </summary>
    public decimal Subtotal { get; set; }
}
