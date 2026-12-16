
using Microsoft.EntityFrameworkCore;
using OrderManagement.Api.Entities;

namespace OrderManagement.Api.Data;
/// <summary>
/// Initializes the database with default seed data.
/// </summary>
public static class DbInitializer
{
    /// <summary>
    /// Seeds the database with initial data when needed.
    /// </summary>
    /// <param name="context">The application database context.</param>
    public static async Task SeedAsync(
        ApplicationDbContext context)
    {
        if (await context.Products.AnyAsync())
        {
            return;
        }

        var products = new List<Product>
        {
            new()
            {
                Name = "Mechanical Keyboard",
                Price = 750000,
                StockQuantity = 20
            },
            new()
            {
                Name = "Gaming Mouse",
                Price = 350000,
                StockQuantity = 30
            },
            new()
            {
                Name = "Gaming Headset",
                Price = 550000,
                StockQuantity = 15
            },
            new()
            {
                Name = "Monitor 24 Inch",
                Price = 1850000,
                StockQuantity = 10
            }
        };

        await context.Products.AddRangeAsync(products);
        await context.SaveChangesAsync();
    }
}
