using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Api.Data;
using OrderManagement.Api.DTOs.General;
using OrderManagement.Api.DTOs.Orders;
using OrderManagement.Api.Entities;
using OrderManagement.Api.Exceptions;
using OrderManagement.Api.Services.Helpers;
using OrderManagement.Api.Services.Interface;
using OrderManagement.Api.Utilities.Enum;
using System.Threading;

namespace OrderManagement.Api.Services.Service;

/// <summary>
/// Provides business logic for managing customer orders.
/// </summary>
public class OrderService : IOrderService
{
    private readonly ApplicationDbContext _context;
    private readonly IServiceScopeFactory _scopeFactory;
    /// <summary>
    /// Initializes a new instance of the <see cref="OrderService"/> class.
    /// </summary>
    /// <param name="context">The application database context.</param>
    /// <param name="scopeFactory">The service scope factory.</param>
    public OrderService(
        ApplicationDbContext context,
        IServiceScopeFactory scopeFactory)
    {
        _context = context;
        _scopeFactory = scopeFactory;
    }


    /// <summary>
    /// Updates the status of an existing order.
    /// </summary>
    /// <param name="orderId">The order identifier.</param>
    /// <param name="newStatus">The new order status.</param>
    /// <param name="idempotencyKey">The optional idempotency key.</param>
    /// <returns>The updated order, or null if not found.</returns>
    public async Task<OrderResponse?> UpdateOrderStatusAsync(
        int orderId,
        StatusOrder newStatus,
        string? idempotencyKey = null)
    {
        if (orderId <= 0)
            throw new ArgumentException("Invalid order ID.");

        if (!System.Enum.IsDefined(typeof(StatusOrder), newStatus))
            throw new ArgumentException("Invalid order status.");

        var isCancellation = newStatus == StatusOrder.Cancelled;

        string? requestHash = null;

        if (isCancellation)
        {
            if (string.IsNullOrWhiteSpace(idempotencyKey) ||
                idempotencyKey.Length > 100)
            {
                throw new ArgumentException(
                    "A valid Idempotency-Key is required.");
            }

            requestHash = Convert.ToHexString(
                System.Security.Cryptography.SHA256.HashData(
                    System.Text.Encoding.UTF8.GetBytes(
                        $"CancelOrder:{orderId}")));

            var existing = await FindExistingOrderAsync(
                _context,
                idempotencyKey,
                requestHash,
                OperationEnum.CancelOrder);

            if (existing != null)
                return existing;
        }

        try
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            IdempotencyRecord? idempotencyRecord = null;

            if (isCancellation)
            {
                idempotencyRecord = new IdempotencyRecord
                {
                    Operation = OperationEnum.CancelOrder,
                    IdempotencyKey = idempotencyKey!,
                    RequestHash = requestHash!,
                    OrderId = null
                };

                _context.IdempotencyRecords.Add(idempotencyRecord);

                await _context.SaveChangesAsync();
            }

            var order = await _context.Orders
                .Include(data => data.Items)
                    .ThenInclude(data => data.Product)
                .FirstOrDefaultAsync(
                    order => order.Id == orderId
                    );

            if (order == null)
            {
                throw new KeyNotFoundException(
                    $"Order with ID {orderId} was not found.");
            }

            var allowedTransitions =
                new Dictionary<StatusOrder, StatusOrder[]>
                {
                    [StatusOrder.Pending] =
                        [StatusOrder.Confirmed, StatusOrder.Cancelled],

                    [StatusOrder.Confirmed] =
                        [StatusOrder.Shipping, StatusOrder.Cancelled],

                    [StatusOrder.Shipping] =
                        [StatusOrder.Delivered],

                    [StatusOrder.Delivered] = [],

                    [StatusOrder.Cancelled] = []
                };

            if (!allowedTransitions.TryGetValue(
                    order.Status, out var allowedStatuses)
                || !allowedStatuses.Contains(newStatus))
            {
                throw new InvalidOperationException(
                    $"Cannot change order status from {order.Status} to {newStatus}.");
            }

            if (isCancellation)
            {
                var productsToRestock = order.Items
                    .GroupBy(item => item.ProductId)
                    .Select(group => new
                    {
                        ProductId = group.Key,
                        Quantity = group.Sum(item => item.Quantity)
                    })
                    .ToList();

                foreach (var item in productsToRestock)
                {
                    var affectedRows =
                        await _context.Database.ExecuteSqlInterpolatedAsync(
                            $"""
                        UPDATE [Products]
                        SET [StockQuantity] = [StockQuantity] + {item.Quantity}
                        WHERE [Id] = {item.ProductId}
                        """);

                    if (affectedRows == 0)
                    {
                        throw new KeyNotFoundException(
                            $"Product with ID {item.ProductId} was not found.");
                    }
                }
            }

            order.Status = newStatus;
            order.UpdatedAt = DateTime.UtcNow;

            if (idempotencyRecord != null)
                idempotencyRecord.OrderId = order.Id;

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            var products = order.Items.ToDictionary(
                item => item.ProductId,
                item => item.Product);

            return MapToResponse(order, products);
        }
        catch (DbUpdateException ex) when (
            isCancellation && IsUniqueViolation(ex))
        {
            await using var scope = _scopeFactory.CreateAsyncScope();

            var freshContext = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var winner = await FindExistingOrderAsync(
                freshContext,
                idempotencyKey!,
                requestHash!,
                OperationEnum.CancelOrder);

            if (winner != null)
                return winner;

            throw;
        }
    }



    /// <summary>
    /// Retrieves orders with pagination, filtering, and sorting.
    /// </summary>
    /// <param name="request">The order query parameters.</param>
    /// <returns>A paginated collection of orders.</returns>
    public async Task<PagedResponse<OrderResponse>> GetAllOrderAsync(
        OrderQueryRequest request)
    {
        if (request.Status.HasValue &&
            !Enum.IsDefined(typeof(StatusOrder), request.Status.Value))
        {
            throw new ArgumentException("Invalid order status.");
        }

        if (request.CustomerId.HasValue && request.CustomerId <= 0)
        {
            throw new ArgumentException("CustomerId must be greater than 0.");
        }

        if (request.StartDate.HasValue &&
            request.EndDate.HasValue &&
            request.StartDate.Value > request.EndDate.Value)
        {
            throw new ArgumentException(
                "StartDate cannot be later than EndDate.");
        }

        var page = Math.Max(request.Page, 1);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        IQueryable<Order> query = _context.Orders.AsNoTracking();

        if (request.Status.HasValue)
        {
            query = query.Where(order =>
                order.Status == request.Status.Value);
        }

        if (request.CustomerId.HasValue)
        {
            query = query.Where(order =>
                order.CustomerId == request.CustomerId.Value);
        }

        if (request.StartDate.HasValue)
        {
            var startDate = request.StartDate.Value;

            query = query.Where(order =>
                order.CreatedAt >= startDate);
        }

        if (request.EndDate.HasValue)
        {
            var endDateExclusive = request.EndDate.Value.Date.AddDays(1);

            query = query.Where(order =>
                order.CreatedAt < endDateExclusive);
        }

        query = request.SortBy?.ToLowerInvariant() switch
        {
            "createdat" => request.SortDescending
                ? query.OrderByDescending(order => order.CreatedAt)
                    .ThenByDescending(order => order.Id)
                : query.OrderBy(order => order.CreatedAt)
                    .ThenBy(order => order.Id),

            "totalamount" => request.SortDescending
                ? query.OrderByDescending(order => order.TotalAmount)
                    .ThenByDescending(order => order.Id)
                : query.OrderBy(order => order.TotalAmount)
                    .ThenBy(order => order.Id),

            "customerid" => request.SortDescending
                ? query.OrderByDescending(order => order.CustomerId)
                    .ThenByDescending(order => order.Id)
                : query.OrderBy(order => order.CustomerId)
                    .ThenBy(order => order.Id),

            "status" => request.SortDescending
                ? query.OrderByDescending(order => order.Status)
                    .ThenByDescending(order => order.Id)
                : query.OrderBy(order => order.Status)
                    .ThenBy(order => order.Id),

            _ => throw new ArgumentException("Invalid SortBy value.")
        };

        var totalRecords = await query.CountAsync();

        var orders = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(order => order.Items)
                .ThenInclude(item => item.Product)
            .ToListAsync();

        var data = orders.Select(order =>
        {
            var products = order.Items.ToDictionary(
                item => item.ProductId,
                item => item.Product);

            return MapToResponse(order, products);
        }).ToList();

        return new PagedResponse<OrderResponse>
        {
            Data = data,
            Page = page,
            PageSize = pageSize,
            TotalRecords = totalRecords,
            TotalPages = (int)Math.Ceiling(
                totalRecords / (double)pageSize)
        };
    }

    /// <summary>
    /// Retrieves an order by its identifier.
    /// </summary>
    /// <param name="orderId">The order identifier.</param>
    /// <returns>The order if found; otherwise, null.</returns>
    public async Task<OrderResponse?> GetOrderByIdAsync(int orderId)
    {
        if(orderId < 0)
        {
            throw new ArgumentException("Order Id cannot be less than 1");
        }

        var orderData = await _context.Orders.AsNoTracking().Include(item => item.Items).ThenInclude(item => item.Product).SingleOrDefaultAsync(order => order.Id == orderId);

        if(orderData == null)
        {
            return null;
        }
        var productDictionary = orderData.Items.ToDictionary(item => item.ProductId, item => item.Product);

        return MapToResponse(orderData,productDictionary);
    }
    /// <summary>
    /// Creates a new order and reserves the requested product stock.
    /// </summary>
    /// <param name="request">The order creation request.</param>
    /// <param name="idempotencyKey">The idempotency key.</param>
    /// <returns>The newly created order.</returns>
    public async Task<OrderResponse> CreateOrderAsync(
        CreateOrderRequest request,
        string idempotencyKey)
    {
        if (request.Items == null || request.Items.Count == 0)
        {
            throw new ArgumentException(
                "Order must contain at least one item.");
        }

        if (request.Items.Any(item =>
            item.ProductId <= 0 || item.Quantity <= 0))
        {
            throw new ArgumentException(
                "Product ID and quantity must be greater than zero.");
        }

        if (request.CustomerId <= 0)
        {
            throw new ArgumentException(
                "Customer ID must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(request.ShippingAddress))
        {
            throw new ArgumentException(
                "Shipping address is required.");
        }

        if (string.IsNullOrWhiteSpace(idempotencyKey) ||
            idempotencyKey.Length > 100)
        {
            throw new ArgumentException(
                "A valid Idempotency-Key is required.");
        }

        var requestHash = RequestHashHelper.Generate(request);

        var existing = await FindExistingOrderAsync(
            _context,
            idempotencyKey,
            requestHash,
            OperationEnum.CreateOrder);

        if (existing != null)
        {
            return existing;
        }

        try
        {
            return await CreateNewOrderAsync(
                request,
                idempotencyKey,
                requestHash);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            await using var scope = _scopeFactory.CreateAsyncScope();

            var freshContext = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var winner = await FindExistingOrderAsync(
                freshContext,
                idempotencyKey,
                requestHash,
                OperationEnum.CreateOrder);

            if (winner != null)
            {
                return winner;
            }

            throw;
        }
    }

    private async Task<OrderResponse> CreateNewOrderAsync(
        CreateOrderRequest request,
        string idempotencyKey,
        string requestHash)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();

        var idempotencyRecord = new IdempotencyRecord
        {
            Operation = OperationEnum.CreateOrder,
            IdempotencyKey = idempotencyKey,
            RequestHash = requestHash,
            OrderId = null
        };

        _context.IdempotencyRecords.Add(idempotencyRecord);

        await _context.SaveChangesAsync();

        var requestedItems = request.Items
            .GroupBy(item => item.ProductId)
            .Select(group => new
            {
                ProductId = group.Key,
                Quantity = group.Sum(item => item.Quantity)
            })
            .OrderBy(item => item.ProductId)
            .ToList();

        var productIds = requestedItems
            .Select(item => item.ProductId)
            .ToList();

        var products = await _context.Products
            .AsNoTracking()
            .Where(product => productIds.Contains(product.Id))
            .ToDictionaryAsync(
                product => product.Id);

        foreach (var item in requestedItems)
        {
            if (!products.ContainsKey(item.ProductId))
            {
                throw new KeyNotFoundException($"Product with ID {item.ProductId} was not found.");
            }
        }

        decimal totalAmount = 0;

        var orderItems = new List<OrderItem>();

        foreach (var item in requestedItems)
        {
            var product = products[item.ProductId];

            var affectedRows =
                await _context.Database.ExecuteSqlInterpolatedAsync(
                    $"""
                    UPDATE [Products]
                    SET [StockQuantity] = [StockQuantity] - {item.Quantity}
                    WHERE [Id] = {item.ProductId}
                    AND [StockQuantity] >= {item.Quantity}
                    """);

            if (affectedRows == 0)
            {
                throw new InvalidOperationException($"Insufficient stock for product: {product.Name}.");
            }

            var subtotal = product.Price * item.Quantity;

            totalAmount += subtotal;

            orderItems.Add(new OrderItem
            {
                ProductId = product.Id,
                Quantity = item.Quantity,
                UnitPrice = product.Price
            });
        }

        var order = new Order
        {
            CustomerId = request.CustomerId,
            ShippingAddress = request.ShippingAddress.Trim(),
            Status = StatusOrder.Pending,
            TotalAmount = totalAmount,
            CreatedAt = DateTime.UtcNow,
            Items = orderItems
        };

        _context.Orders.Add(order);

        await _context.SaveChangesAsync();

        idempotencyRecord.OrderId = order.Id;

        await _context.SaveChangesAsync();

        await transaction.CommitAsync();

        return MapToResponse(order, products);
    }

    private static async Task<OrderResponse?> FindExistingOrderAsync(
        ApplicationDbContext context,
        string key,
        string requestHash,
        OperationEnum operation)
    {
        var record = await context.IdempotencyRecords
            .AsNoTracking()
            .Include(record => record.Order)
                .ThenInclude(order => order!.Items)
                    .ThenInclude(item => item.Product)
            .FirstOrDefaultAsync(
                record => record.IdempotencyKey == key && record.Operation == operation);

        if (record == null)
        {
            return null;
        }

        if (!string.Equals(
            record.RequestHash,
            requestHash,
            StringComparison.Ordinal))
        {
            throw new IdempotencyConflictException("Idempotency key has already been used with a different request.");
        }
        if (record.Order == null)
        {
            throw new IdempotencyInProgressException("The request with this idempotency key is still processing.");
        }

        var products = record.Order.Items.ToDictionary(
            item => item.ProductId,
            item => item.Product);

        return MapToResponse(record.Order, products);
    }

    private static OrderResponse MapToResponse(
        Order order,
        IDictionary<int, Product> products)
    {
        return new OrderResponse
        {
            Id = order.Id,
            CustomerId = order.CustomerId,
            ShippingAddress = order.ShippingAddress,
            Status = order.Status,
            TotalAmount = order.TotalAmount,
            CreatedAt = order.CreatedAt,
            Items = order.Items.Select(item =>
                new OrderItemResponse
                {
                    ProductId = item.ProductId,
                    ProductName = products[item.ProductId].Name,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    Subtotal = item.UnitPrice * item.Quantity
                }).ToList()
        };
    }

    private static bool IsUniqueViolation(
        DbUpdateException exception)
    {
        return exception.InnerException is SqlException sqlException
            && (sqlException.Number == 2601 ||
                sqlException.Number == 2627);
    }
}
