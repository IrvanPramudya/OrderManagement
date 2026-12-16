
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Api.Data;
using OrderManagement.Api.DTOs.Orders;
using OrderManagement.Api.Entities;
using OrderManagement.Api.Services.Interface;
using OrderManagement.Api.Services.Service;
using Xunit;

namespace OrderManagement.Tests.Integration;

public class ConcurrentStockTests
{
    private const string ConnectionString =
        "Data Source=(localdb)\\MSSQLLocalDB;" +
        "Initial Catalog=OrderManagementTestDb;" +
        "Integrated Security=True;" +
        "Connect Timeout=30;" +
        "Encrypt=False;";

    [Fact]
    public async Task CreateOrder_ConcurrentRequests_OnlyOneShouldSucceed()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(ConnectionString));

        services.AddScoped<IOrderService, OrderService>();

        await using var provider = services.BuildServiceProvider();

        // Siapkan database khusus testing.
        using (var scope = provider.CreateScope())
        {
            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            await context.Database.EnsureDeletedAsync();
            await context.Database.EnsureCreatedAsync();

            context.Products.Add(new Product
            {
                Name = "Test Product",
                Price = 10000,
                StockQuantity = 15
            });

            await context.SaveChangesAsync();
        }

        // Act
        async Task<(bool Success, Exception? Error)> CreateOrder(
            string idempotencyKey)
        {
            using var scope = provider.CreateScope();

            var orderService = scope.ServiceProvider
                .GetRequiredService<IOrderService>();

            var request = new CreateOrderRequest
            {
                CustomerId = 1,
                ShippingAddress = "Test Address",
                Items =
                [
                    new CreateOrderItemRequest
                    {
                        ProductId = 1,
                        Quantity = 10
                    }
                ]
            };

            try
            {
                await orderService.CreateOrderAsync(
                    request,
                    idempotencyKey);

                return (true, null);
            }
            catch (Exception ex)
            {
                return (false, ex);
            }
        }

        var results = await Task.WhenAll(
            CreateOrder("concurrent-key-1"),
            CreateOrder("concurrent-key-2")
        );

        var successfulResult = Assert.Single(
             results,
             result => result.Success);

        var failedResult = Assert.Single(
            results,
            result => !result.Success);

        Assert.IsType<InvalidOperationException>(failedResult.Error);

        using (var scope = provider.CreateScope())
        {
            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var product = await context.Products
                .AsNoTracking()
                .SingleAsync();

            var orderCount = await context.Orders.CountAsync();

            Assert.Equal(5, product.StockQuantity);
            Assert.Equal(1, orderCount);
        }
    }
}
