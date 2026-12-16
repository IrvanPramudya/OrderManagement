using OrderManagement.Api.DTOs.Orders;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace OrderManagement.Api.Services.Helpers;

/// <summary>
/// Provides helper methods for generating request hashes.
/// </summary>
public static class RequestHashHelper
{
    /// <summary>
    /// Generates a SHA-256 hash from an order creation request.
    /// </summary>
    /// <param name="request">The order creation request.</param>
    /// <returns>A hexadecimal representation of the request hash.</returns>
    public static string Generate(CreateOrderRequest request)
    {
        var normalizedRequest = new
        {
            request.CustomerId,
            ShippingAddress = request.ShippingAddress.Trim(),
            Items = request.Items
                .GroupBy(item => item.ProductId)
                .Select(group => new
                {
                    ProductId = group.Key,
                    Quantity = group.Sum(item => item.Quantity)
                })
                .OrderBy(item => item.ProductId)
                .ToList()
        };

        var json = JsonSerializer.Serialize(normalizedRequest);

        var bytes = Encoding.UTF8.GetBytes(json);

        var hash = SHA256.HashData(bytes);

        return Convert.ToHexString(hash);
    }
}