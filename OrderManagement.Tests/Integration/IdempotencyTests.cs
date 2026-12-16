
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Api.Data;
using OrderManagement.Api.DTOs.Orders;
using OrderManagement.Api.Entities;
using OrderManagement.Api.Exceptions;
using OrderManagement.Api.Services.Interface;
using OrderManagement.Api.Services.Service;
using System.Text.Json;
using Xunit;

namespace OrderManagement.Tests.Integration;

public class IdempotencyTests
{
    private const string ConnectionString =
        "Data Source=(localdb)\\MSSQLLocalDB;" +
        "Initial Catalog=OrderManagementIdempotencyTestDb;" +
        "Integrated Security=True;" +
        "Connect Timeout=30;" +
        "Encrypt=False;";

    [Fact]
    public async Task CreateOrder_SameIdempotencyKey_ShouldReturnSameOrder()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(ConnectionString));

        services.AddScoped<IOrderService, OrderService>();

        await using var provider = services.BuildServiceProvider();

        using (var scope = provider.CreateScope())
        {
            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            await context.Database.EnsureDeletedAsync();
            await context.Database.EnsureCreatedAsync();

            context.Products.Add(new Product
            {
                Name = "Idempotency Test Product",
                Price = 10000,
                StockQuantity = 20
            });

            await context.SaveChangesAsync();
        }

        var request = new CreateOrderRequest
        {
            CustomerId = 1,
            ShippingAddress = "Test Address",
            Items =
            [
                new CreateOrderItemRequest
                {
                    ProductId = 1,
                    Quantity = 5
                }
            ]
        };

        const string idempotencyKey = "same-idempotency-key";

        async Task<(bool Success, OrderResponse? Response, Exception? Error)>
            CreateOrder()
        {
            using var scope = provider.CreateScope();

            var orderService = scope.ServiceProvider
                .GetRequiredService<IOrderService>();

            try
            {
                var response = await orderService.CreateOrderAsync(
                    request,
                    idempotencyKey);

                return (true, response, null);
            }
            catch (Exception ex)
            {
                return (false, null, ex);
            }
        }

        var results = await Task.WhenAll(
            CreateOrder(),
            CreateOrder()
        );

        Assert.All(results, result =>
        {
            Assert.True(
                result.Success,
                result.Error?.ToString());

            Assert.NotNull(result.Response);
        });

        var firstResponse = Assert.IsType<OrderResponse>(results[0].Response);
        var secondResponse = Assert.IsType<OrderResponse>(results[1].Response);

        Assert.Equal(firstResponse.Id, secondResponse.Id);
        Assert.Equal(firstResponse.CustomerId, secondResponse.CustomerId);
        Assert.Equal(firstResponse.ShippingAddress, secondResponse.ShippingAddress);
        Assert.Equal(firstResponse.Status, secondResponse.Status);
        Assert.Equal(firstResponse.TotalAmount, secondResponse.TotalAmount);

        Assert.Equal(
            firstResponse.CreatedAt.Ticks,
            secondResponse.CreatedAt.Ticks);

        Assert.Equal(
            firstResponse.Items.OrderBy(x => x.ProductId)
                .Select(x => new
                {
                    x.ProductId,
                    x.ProductName,
                    x.Quantity,
                    x.UnitPrice,
                    x.Subtotal
                }),
            secondResponse.Items.OrderBy(x => x.ProductId)
                .Select(x => new
                {
                    x.ProductId,
                    x.ProductName,
                    x.Quantity,
                    x.UnitPrice,
                    x.Subtotal
                }));
    }


    [Fact]
    public async Task CreateOrder_SameKeyDifferentRequest_ShouldThrowConflict()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(ConnectionString));

        services.AddScoped<IOrderService, OrderService>();

        await using var provider = services.BuildServiceProvider();

        using (var scope = provider.CreateScope())
        {
            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            await context.Database.EnsureDeletedAsync();
            await context.Database.EnsureCreatedAsync();

            context.Products.Add(new Product
            {
                Name = "Conflict Test Product",
                Price = 10000,
                StockQuantity = 20
            });

            await context.SaveChangesAsync();
        }

        const string idempotencyKey = "conflict-test-key";

        var firstRequest = new CreateOrderRequest
        {
            CustomerId = 1,
            ShippingAddress = "Test Address",
            Items =
            [
                new CreateOrderItemRequest
            {
                ProductId = 1,
                Quantity = 5
            }
            ]
        };

        var secondRequest = new CreateOrderRequest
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

        // Act & Assert
        using (var scope = provider.CreateScope())
        {
            var orderService = scope.ServiceProvider
                .GetRequiredService<IOrderService>();

            var firstResponse = await orderService.CreateOrderAsync(
                firstRequest,
                idempotencyKey);

            Assert.NotNull(firstResponse);
        }

        using (var scope = provider.CreateScope())
        {
            var orderService = scope.ServiceProvider
                .GetRequiredService<IOrderService>();

            await Assert.ThrowsAsync<IdempotencyConflictException>(
                () => orderService.CreateOrderAsync(
                    secondRequest,
                    idempotencyKey));
        }

        using (var scope = provider.CreateScope())
        {
            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var product = await context.Products
                .AsNoTracking()
                .SingleAsync();

            var orderCount = await context.Orders.CountAsync();

            Assert.Equal(15, product.StockQuantity);
            Assert.Equal(1, orderCount);
        }
    }

}
