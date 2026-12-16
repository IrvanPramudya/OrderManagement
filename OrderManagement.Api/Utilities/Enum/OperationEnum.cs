namespace OrderManagement.Api.Utilities.Enum;

/// <summary>
/// Defines the operations that support idempotency.
/// </summary>
public enum OperationEnum
{
    /// <summary>
    /// Represents the order creation operation.
    /// </summary>
    CreateOrder,

    /// <summary>
    /// Represents the order cancellation operation.
    /// </summary>
    CancelOrder
}