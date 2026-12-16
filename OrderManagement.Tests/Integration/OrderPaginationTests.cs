
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Api.Data;
using OrderManagement.Api.DTOs.General;
using OrderManagement.Api.DTOs.Orders;
using OrderManagement.Api.Entities;
using OrderManagement.Api.Services.Interface;
using OrderManagement.Api.Services.Service;
using OrderManagement.Api.Utilities.Enum;
using OrderManagement.Tests.Integration;

namespace OrderManagement.Tests.Integration;

public class OrderPaginationTests
{
    private const string ConnectionString =
        "Data Source=(localdb)\\MSSQLLocalDB;" +
        "Initial Catalog=OrderManagementPaginationTestDb;" +
        "Integrated Security=True;Connect Timeout=30;";

    private ServiceProvider CreateServiceProvider()
    {
        var services = new ServiceCollection();

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(ConnectionString));

        services.AddScoped<IOrderService, OrderService>();

        return services.BuildServiceProvider();
    }

    private async Task SeedOrdersAsync()
    {
        await using var provider = CreateServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        await context.Database.EnsureDeletedAsync();
        await context.Database.EnsureCreatedAsync();

        var orders = Enumerable.Range(1, 25)
            .Select(index => new Order
            {
                CustomerId = index,
                ShippingAddress = $"Address {index}",
                TotalAmount = index * 100,
                CreatedAt = DateTime.UtcNow.AddMinutes(-index)
            })
            .ToList();

        await context.Orders.AddRangeAsync(orders);
        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task GetAllOrder_DefaultRequest_ReturnsFirstPage()
    {
        await SeedOrdersAsync();

        await using var provider = CreateServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        var service = scope.ServiceProvider
            .GetRequiredService<IOrderService>();

        var result = await service.GetAllOrderAsync(
            new OrderQueryRequest());

        Assert.Equal(10, result.Data.Count);
        Assert.Equal(1, result.Page);
        Assert.Equal(10, result.PageSize);
        Assert.Equal(25, result.TotalRecords);
        Assert.Equal(3, result.TotalPages);

        Assert.False(result.HasPreviousPage);
        Assert.True(result.HasNextPage);
    }

    [Fact]
    public async Task GetAllOrder_SecondPage_ReturnsCorrectData()
    {
        await SeedOrdersAsync();

        await using var provider = CreateServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        var service = scope.ServiceProvider
            .GetRequiredService<IOrderService>();

        var request = new OrderQueryRequest
        {
            Page = 2,
            PageSize = 10
        };

        var result = await service.GetAllOrderAsync(request);

        Assert.Equal(10, result.Data.Count);
        Assert.Equal(2, result.Page);
        Assert.Equal(10, result.PageSize);
        Assert.Equal(25, result.TotalRecords);
        Assert.Equal(3, result.TotalPages);

        Assert.True(result.HasPreviousPage);
        Assert.True(result.HasNextPage);
    }

    [Fact]
    public async Task GetAllOrder_LastPage_ReturnsRemainingData()
    {
        await SeedOrdersAsync();

        await using var provider = CreateServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        var service = scope.ServiceProvider
            .GetRequiredService<IOrderService>();

        var request = new OrderQueryRequest
        {
            Page = 3,
            PageSize = 10
        };

        var result = await service.GetAllOrderAsync(request);

        Assert.Equal(5, result.Data.Count);
        Assert.Equal(3, result.Page);
        Assert.Equal(25, result.TotalRecords);
        Assert.Equal(3, result.TotalPages);

        Assert.True(result.HasPreviousPage);
        Assert.False(result.HasNextPage);
    }


    [Fact]
    public async Task GetAllOrder_FilterByCustomerId_ReturnsMatchingOrders()
    {
        await SeedOrdersAsync();

        await using var provider = CreateServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        var service = scope.ServiceProvider
            .GetRequiredService<IOrderService>();

        var request = new OrderQueryRequest
        {
            CustomerId = 5
        };

        var result = await service.GetAllOrderAsync(request);

        Assert.Equal(1, result.TotalRecords);
        Assert.Single(result.Data);
        Assert.All(result.Data, order =>
            Assert.Equal(5, order.CustomerId));
    }

    [Fact]
    public async Task GetAllOrder_FilterByStatus_ReturnsMatchingOrders()
    {
        await SeedOrdersAsync();

        await using var provider = CreateServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        var context = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var orders = await context.Orders
            .OrderBy(order => order.Id)
            .Take(5)
            .ToListAsync();

        foreach (var order in orders)
        {
            order.Status = StatusOrder.Confirmed;
        }

        await context.SaveChangesAsync();

        var service = scope.ServiceProvider
            .GetRequiredService<IOrderService>();

        var request = new OrderQueryRequest
        {
            Status = StatusOrder.Confirmed
        };

        var result = await service.GetAllOrderAsync(request);

        Assert.Equal(5, result.TotalRecords);
        Assert.Equal(5, result.Data.Count);

        Assert.All(result.Data, order =>
            Assert.Equal(StatusOrder.Confirmed, order.Status));
    }

    [Fact]
    public async Task GetAllOrder_FilterByDateRange_ReturnsMatchingOrders()
    {
        await SeedOrdersAsync();

        await using var provider = CreateServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        var service = scope.ServiceProvider
            .GetRequiredService<IOrderService>();

        var request = new OrderQueryRequest
        {
            StartDate = DateTime.UtcNow.Date,
            EndDate = DateTime.UtcNow.Date
        };

        var result = await service.GetAllOrderAsync(request);

        Assert.Equal(25, result.TotalRecords);
        Assert.Equal(10, result.Data.Count);

        Assert.All(result.Data, order =>
        {
            Assert.True(order.CreatedAt >= DateTime.UtcNow.Date);
            Assert.True(order.CreatedAt < DateTime.UtcNow.Date.AddDays(1));
        });
    }


    [Fact]
    public async Task GetAllOrder_SortByTotalAmountDescending_ReturnsSortedOrders()
    {
        await SeedOrdersAsync();

        await using var provider = CreateServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        var service = scope.ServiceProvider
            .GetRequiredService<IOrderService>();

        var request = new OrderQueryRequest
        {
            SortBy = "totalAmount",
            SortDescending = true,
            PageSize = 25
        };

        var result = await service.GetAllOrderAsync(request);

        Assert.Equal(25, result.Data.Count);

        var amounts = result.Data
            .Select(order => order.TotalAmount)
            .ToList();

        Assert.Equal(
            amounts.OrderByDescending(amount => amount),
            amounts);
    }


    [Fact]
    public async Task GetAllOrder_SortByCreatedAtAscending_ReturnsSortedOrders()
    {
        await SeedOrdersAsync();

        await using var provider = CreateServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        var service = scope.ServiceProvider
            .GetRequiredService<IOrderService>();

        var request = new OrderQueryRequest
        {
            SortBy = "createdAt",
            SortDescending = false,
            PageSize = 25
        };

        var result = await service.GetAllOrderAsync(request);

        Assert.Equal(25, result.Data.Count);

        var dates = result.Data
            .Select(order => order.CreatedAt)
            .ToList();

        Assert.Equal(
            dates.OrderBy(date => date),
            dates);
    }

    [Fact]
    public async Task GetAllOrder_InvalidSortBy_ShouldThrowArgumentException()
    {
        await SeedOrdersAsync();

        await using var provider = CreateServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        var service = scope.ServiceProvider
            .GetRequiredService<IOrderService>();

        var request = new OrderQueryRequest
        {
            SortBy = "invalidColumn"
        };

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.GetAllOrderAsync(request));
    }

    [Fact]
    public async Task GetAllOrder_InvalidDateRange_ShouldThrowArgumentException()
    {
        await SeedOrdersAsync();

        await using var provider = CreateServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        var service = scope.ServiceProvider
            .GetRequiredService<IOrderService>();

        var request = new OrderQueryRequest
        {
            StartDate = new DateTime(2026, 12, 20),
            EndDate = new DateTime(2026, 12, 10)
        };

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.GetAllOrderAsync(request));
    }



}
