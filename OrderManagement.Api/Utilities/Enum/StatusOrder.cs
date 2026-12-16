namespace OrderManagement.Api.Utilities.Enum;

/// <summary>
/// Defines the possible statuses of an order.
/// </summary>
public enum StatusOrder
{
    /// <summary>
    /// The order is awaiting confirmation.
    /// </summary>
    Pending = 1,

    /// <summary>
    /// The order has been confirmed.
    /// </summary>
    Confirmed = 2,

    /// <summary>
    /// The order has been cancelled.
    /// </summary>
    Cancelled = 3,

    /// <summary>
    /// The order is being shipped.
    /// </summary>
    Shipping = 4,

    /// <summary>
    /// The order has been delivered.
    /// </summary>
    Delivered = 5
}