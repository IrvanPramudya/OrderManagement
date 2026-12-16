
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Api.DTOs.General;
using OrderManagement.Api.DTOs.Orders;
using OrderManagement.Api.Exceptions;
using OrderManagement.Api.Services.Interface;

namespace OrderManagement.Api.Controllers;

/// <summary>
/// Provides endpoints for managing customer orders.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    /// <summary>
    /// Initializes a new instance of the <see cref="OrdersController"/> class.
    /// </summary>
    /// <param name="orderService">The order service.</param>
    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    /// <summary>
    /// Creates a new order.
    /// </summary>
    /// <param name="idempotencyKey">
    /// Unique key used to prevent duplicate order creation.
    /// </param>
    /// <param name="request">The order creation request.</param>
    /// <returns>The created order.</returns>
    /// <response code="201">Order successfully created.</response>
    /// <response code="400">Invalid request or missing Idempotency-Key.</response>
    /// <response code="404">Referenced product was not found.</response>
    /// <response code="409">Idempotency conflict or insufficient stock.</response>
    [HttpPost]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateOrder(
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        [FromBody] CreateOrderRequest request)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return BadRequest(new
            {
                message = "Idempotency-Key header is required."
            });
        }

        if (idempotencyKey.Length > 100)
        {
            return BadRequest(new
            {
                message = "Idempotency-Key cannot exceed 100 characters."
            });
        }

        try
        {
            var result = await _orderService.CreateOrderAsync(
                request,
                idempotencyKey);

            return CreatedAtAction(
                nameof(GetOrderById),
                new { orderId = result.Id },
                result
            );
        }
        catch (IdempotencyConflictException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (IdempotencyInProgressException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Retrieves orders with optional filtering, sorting, and pagination.
    /// </summary>
    /// <param name="request">The filtering, sorting, and pagination parameters.</param>
    /// <returns>A paginated list of orders.</returns>
    /// <response code="200">Orders successfully retrieved.</response>
    /// <response code="400">Invalid query parameters.</response>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<OrderResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAllOrder(
        [FromQuery] OrderQueryRequest request)
    {
        var result = await _orderService.GetAllOrderAsync(request);

        return Ok(result);
    }

    /// <summary>
    /// Retrieves an order by its ID.
    /// </summary>
    /// <param name="orderId">The ID of the order.</param>
    /// <returns>The requested order.</returns>
    /// <response code="200">Order successfully retrieved.</response>
    /// <response code="400">Invalid order ID.</response>
    /// <response code="404">Order not found.</response>
    [HttpGet("{orderId:int}")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOrderById(int orderId)
    {
        if (orderId <= 0)
        {
            return BadRequest(new
            {
                message = "Order ID must be greater than 0."
            });
        }

        var result = await _orderService.GetOrderByIdAsync(orderId);

        if (result == null)
        {
            return NotFound(new
            {
                message = $"Order with ID {orderId} was not found."
            });
        }

        return Ok(result);
    }

    /// <summary>
    /// Updates the status of an existing order.
    /// </summary>
    /// <param name="id">The ID of the order to update.</param>
    /// <param name="request">The new order status.</param>
    /// <param name="idempotencyKey">
    /// Unique key used to prevent duplicate cancellation operations.
    /// </param>
    /// <returns>The updated order.</returns>
    /// <response code="200">Order status successfully updated.</response>
    /// <response code="400">Invalid order ID or status.</response>
    /// <response code="404">Order not found.</response>
    /// <response code="409">Invalid status transition, idempotency conflict, or concurrency conflict.</response>
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateOrderStatus(
        int id,
        [FromBody] UpdateOrderStatusRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey)
    {
        try
        {
            var result = await _orderService.UpdateOrderStatusAsync(
                id,
                request.Status,
                idempotencyKey);

            if (result == null)
            {
                return NotFound(new
                {
                    message = $"Order with ID {id} was not found."
                });
            }

            return Ok(result);
        }
        catch (IdempotencyConflictException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (IdempotencyInProgressException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new
            {
                message = "Order was modified by another request."
            });
        }
    }
}
