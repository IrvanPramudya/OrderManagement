namespace OrderManagement.Api.Exceptions;

/// <summary>
/// Represents an error indicating that an operation
/// with the same idempotency key is still being processed.
/// </summary>
public class IdempotencyInProgressException : Exception
{
    /// <summary>
    /// Initializes a new instance of the exception.
    /// </summary>
    /// <param name="message">The error message.</param>
    public IdempotencyInProgressException(string message)
        : base(message)
    {
    }
}