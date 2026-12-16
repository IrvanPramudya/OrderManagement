using OrderManagement.Api.DTOs.General;
using OrderManagement.Api.DTOs.Orders;
using OrderManagement.Api.Utilities.Enum;

namespace OrderManagement.Api.Services.Interface;

/// <summary>
/// Defines the operations available for managing orders.
/// </summary>
public interface IOrderService
{
    /// <summary>
    /// Updates the status of an existing order.
    /// </summary>
    /// <param name="orderId">The identifier of the order.</param>
    /// <param name="newStatus">The new status to apply.</param>
    /// <param name="idempotencyKeys">Optional idempotency key.</param>
    /// <returns>The updated order, or null if the order is not found.</returns>
    Task<OrderResponse?> UpdateOrderStatusAsync(
        int orderId,
        StatusOrder newStatus,
        string? idempotencyKeys = null);

    /// <summary>
    /// Creates a new order.
    /// </summary>
    /// <param name="request">The order creation request.</param>
    /// <param name="idempotencyKeys">The idempotency key for the request.</param>
    /// <returns>The created order.</returns>
    Task<OrderResponse> CreateOrderAsync(
        CreateOrderRequest request,
        string idempotencyKeys);

    /// <summary>
    /// Retrieves an order by its identifier.
    /// </summary>
    /// <param name="orderId">The identifier of the order.</param>
    /// <returns>The order if found; otherwise, null.</returns>
    Task<OrderResponse?> GetOrderByIdAsync(int orderId);

    /// <summary>
    /// Retrieves orders using pagination, filtering, and sorting.
    /// </summary>
    /// <param name="request">The query parameters.</param>
    /// <returns>A paginated response containing the matching orders.</returns>
    Task<PagedResponse<OrderResponse>> GetAllOrderAsync(
        OrderQueryRequest request);
}