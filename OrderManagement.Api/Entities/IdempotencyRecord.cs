using OrderManagement.Api.Utilities.Enum;

namespace OrderManagement.Api.Entities;

/// <summary>
/// Represents an idempotency record used to prevent duplicate operations.
/// </summary>
public class IdempotencyRecord
{
    /// <summary>
    /// Gets or sets the unique record identifier.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the idempotency key supplied by the client.
    /// </summary>
    public string IdempotencyKey { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the hash of the original request.
    /// </summary>
    public string RequestHash { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the associated order identifier, if available.
    /// </summary>
    public int? OrderId { get; set; }

    /// <summary>
    /// Gets or sets the date and time when the record was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the associated order.
    /// </summary>
    public Order? Order { get; set; }

    /// <summary>
    /// Gets or sets the type of operation associated with this record.
    /// </summary>
    public OperationEnum Operation { get; set; }
}