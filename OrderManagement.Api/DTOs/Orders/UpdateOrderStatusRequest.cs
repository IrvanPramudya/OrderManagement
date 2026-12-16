using OrderManagement.Api.Utilities.Enum;

namespace OrderManagement.Api.DTOs.Orders;

/// <summary>
/// Represents the request payload for updating an order status.
/// </summary>
public class UpdateOrderStatusRequest
{
    /// <summary>
    /// Gets or sets the new order status.
    /// </summary>
    public StatusOrder Status { get; set; }
}