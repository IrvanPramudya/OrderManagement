
using System.ComponentModel.DataAnnotations;
using OrderManagement.Api.Utilities.Enum;

namespace OrderManagement.Api.DTOs.Orders;

/// <summary>
/// Represents the query parameters for retrieving orders.
/// </summary>
public class OrderQueryRequest : IValidatableObject
{
    /// <summary>
    /// Gets or sets the requested page number. Defaults to 1.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    /// <summary>
    /// Gets or sets the number of records per page. Defaults to 10.
    /// </summary>
    [Range(1, 100)]
    public int PageSize { get; set; } = 10;

    /// <summary>
    /// Gets or sets the optional order status filter.
    /// </summary>
    public StatusOrder? Status { get; set; }

    /// <summary>
    /// Gets or sets the optional customer ID filter.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int? CustomerId { get; set; }

    /// <summary>
    /// Gets or sets the optional start date filter.
    /// </summary>
    public DateTime? StartDate { get; set; }

    /// <summary>
    /// Gets or sets the optional end date filter.
    /// </summary>
    public DateTime? EndDate { get; set; }

    /// <summary>
    /// Gets or sets the property used to sort orders.
    /// Supported values: createdAt, totalAmount, customerId, status.
    /// </summary>
    [RegularExpression("^(createdAt|totalAmount|customerId|status)$",
        ErrorMessage = "Invalid SortBy value.")]
    public string SortBy { get; set; } = "createdAt";

    /// <summary>
    /// Gets or sets whether the sorting order is descending.
    /// Defaults to true.
    /// </summary>
    public bool SortDescending { get; set; } = true;

    /// <summary>
    /// Validates the query parameters.
    /// </summary>
    /// <param name="validationContext">The validation context.</param>
    /// <returns>A collection of validation errors, if any.</returns>
    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (StartDate.HasValue && EndDate.HasValue &&
            StartDate.Value > EndDate.Value)
        {
            yield return new ValidationResult(
                "StartDate cannot be later than EndDate.",
                [nameof(StartDate), nameof(EndDate)]);
        }

        if (Status.HasValue &&
            !Enum.IsDefined(typeof(StatusOrder), Status.Value))
        {
            yield return new ValidationResult(
                "Invalid order status.",
                [nameof(Status)]);
        }
    }
}
