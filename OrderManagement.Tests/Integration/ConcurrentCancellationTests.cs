
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Api.Data;
using OrderManagement.Api.Entities;
using OrderManagement.Api.Services.Interface;
using OrderManagement.Api.Services.Service;
using OrderManagement.Api.Utilities.Enum;
using Xunit;

namespace OrderManagement.Tests.Integration;

public class ConcurrentCancellationTests
{
    private const string ConnectionString =
        "Data Source=(localdb)\\MSSQLLocalDB;" +
        "Initial Catalog=OrderManagementCancellationTestDb;" +
        "Integrated Security=True;" +
        "Connect Timeout=30;" +
        "Encrypt=False;";

    [Fact]
    public async Task CancelOrder_ConcurrentRequests_ShouldRestockOnlyOnce()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(ConnectionString));

        services.AddScoped<IOrderService, OrderService>();

        await using var provider = services.BuildServiceProvider();

        int orderId;

        using (var scope = provider.CreateScope())
        {
            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            await context.Database.EnsureDeletedAsync();
            await context.Database.EnsureCreatedAsync();

            var product = new Product
            {
                Name = "Cancellation Test Product",
                Price = 10000,
                StockQuantity = 15
            };

            context.Products.Add(product);
            await context.SaveChangesAsync();

            var order = new Order
            {
                CustomerId = 1,
                ShippingAddress = "Test Address",
                Status = StatusOrder.Pending,
                TotalAmount = 50000,
                Items =
                [
                    new OrderItem
                    {
                        ProductId = product.Id,
                        Quantity = 5,
                        UnitPrice = 10000
                    }
                ]
            };

            context.Orders.Add(order);
            await context.SaveChangesAsync();

            orderId = order.Id;
        }

        // Act
        async Task<(bool Success, Exception? Error)> CancelOrder(
            string idempotencyKey)
        {
            using var scope = provider.CreateScope();

            var orderService = scope.ServiceProvider
                .GetRequiredService<IOrderService>();

            try
            {
                await orderService.UpdateOrderStatusAsync(
                    orderId,
                    StatusOrder.Cancelled,
                    idempotencyKey);

                return (true, null);
            }
            catch (Exception ex)
            {
                return (false, ex);
            }
        }

        var results = await Task.WhenAll(
            CancelOrder("cancel-key-1"),
            CancelOrder("cancel-key-2")
        );

        // Assert
        Assert.Single(results, result => result.Success);

        var failedResult = Assert.Single(
            results,
            result => !result.Success);

        Assert.True(
            failedResult.Error is InvalidOperationException
            or DbUpdateConcurrencyException,
            $"Unexpected exception: {failedResult.Error}");

        using (var scope = provider.CreateScope())
        {
            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var product = await context.Products
                .AsNoTracking()
                .SingleAsync();

            var order = await context.Orders
                .AsNoTracking()
                .SingleAsync();

            Assert.Equal(20, product.StockQuantity);
            Assert.Equal(StatusOrder.Cancelled, order.Status);
        }
    }
}
