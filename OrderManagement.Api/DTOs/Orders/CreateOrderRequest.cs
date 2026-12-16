using System.ComponentModel.DataAnnotations;

namespace OrderManagement.Api.DTOs.Orders;

/// <summary>
/// Represents the request payload for creating a new order.
/// </summary>
public class CreateOrderRequest
{
    /// <summary>
    /// Gets or sets the customer ID.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int CustomerId { get; set; }

    /// <summary>
    /// Gets or sets the shipping address.
    /// </summary>
    [Required, MaxLength(500)]
    public string ShippingAddress { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the list of products included in the order.
    /// </summary>
    [Required, MinLength(1)]
    public List<CreateOrderItemRequest> Items { get; set; } = [];
}