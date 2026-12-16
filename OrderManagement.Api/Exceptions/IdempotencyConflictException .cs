namespace OrderManagement.Api.Exceptions;

/// <summary>
/// Represents an error that occurs when an idempotency key
/// is reused with a different request.
/// </summary>
public class IdempotencyConflictException : Exception
{
    /// <summary>
    /// Initializes a new instance of the exception.
    /// </summary>
    /// <param name="message">The error message.</param>
    public IdempotencyConflictException(string message)
        : base(message)
    {
    }
}