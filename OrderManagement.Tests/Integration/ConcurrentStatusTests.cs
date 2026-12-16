
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Api.Data;
using OrderManagement.Api.Entities;
using OrderManagement.Api.Services.Interface;
using OrderManagement.Api.Services.Service;
using OrderManagement.Api.Utilities.Enum;
using Xunit;

namespace OrderManagement.Tests.Integration;

public class ConcurrentStatusTests
{
    private const string ConnectionString =
        "Data Source=(localdb)\\MSSQLLocalDB;" +
        "Initial Catalog=OrderManagementStatusTestDb;" +
        "Integrated Security=True;" +
        "Connect Timeout=30;" +
        "Encrypt=False;";

    [Fact]
    public async Task UpdateOrderStatus_ConcurrentRequests_OnlyOneShouldSucceed()
    {
        var services = new ServiceCollection();

        var barrierInterceptor = new OrderUpdateBarrierInterceptor();

        services.AddDbContext<ApplicationDbContext>(options =>
            options
                .UseSqlServer(ConnectionString)
                .AddInterceptors(barrierInterceptor));

        services.AddScoped<IOrderService, OrderService>();

        await using var provider = services.BuildServiceProvider();

        int orderId;

        using (var scope = provider.CreateScope())
        {
            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            await context.Database.EnsureDeletedAsync();
            await context.Database.EnsureCreatedAsync();

            var order = new Order
            {
                CustomerId = 1,
                ShippingAddress = "Test Address",
                Status = StatusOrder.Pending,
                TotalAmount = 50000
            };

            context.Orders.Add(order);
            await context.SaveChangesAsync();

            orderId = order.Id;
        }

        async Task<(bool Success, Exception? Error)> UpdateStatus(
            StatusOrder status,
            string idempotencyKey)
        {
            using var scope = provider.CreateScope();

            var orderService = scope.ServiceProvider
                .GetRequiredService<IOrderService>();

            try
            {
                await orderService.UpdateOrderStatusAsync(
                    orderId,
                    status,
                    idempotencyKey);

                return (true, null);
            }
            catch (Exception ex)
            {
                return (false, ex);
            }
        }

        var results = await Task.WhenAll(
            UpdateStatus(StatusOrder.Confirmed, "confirm-key-1"),
            UpdateStatus(StatusOrder.Cancelled, "cancel-key-1")
        );

        Assert.Single(results, result => result.Success);

        var failedResult = Assert.Single(
            results,
            result => !result.Success);

        Assert.IsType<DbUpdateConcurrencyException>(
            failedResult.Error);

        Assert.True(
            failedResult.Error is DbUpdateConcurrencyException
            or InvalidOperationException,
            $"Unexpected exception: {failedResult.Error}");

        using (var scope = provider.CreateScope())
        {
            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var order = await context.Orders
                .AsNoTracking()
                .SingleAsync();

            Assert.Contains(
                order.Status,
                new[]
                {
                    StatusOrder.Confirmed,
                    StatusOrder.Cancelled
                });
        }
    }
}
