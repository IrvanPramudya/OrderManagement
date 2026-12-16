
namespace OrderManagement.Api.DTOs.General;

/// <summary>
/// Represents a paginated API response.
/// </summary>
/// <typeparam name="T">The type of data returned in each record.</typeparam>
public class PagedResponse<T>
{
    /// <summary>
    /// Gets or sets the records for the current page.
    /// </summary>
    public List<T> Data { get; set; } = [];

    /// <summary>
    /// Gets or sets the current page number.
    /// </summary>
    public int Page { get; set; }

    /// <summary>
    /// Gets or sets the number of records per page.
    /// </summary>
    public int PageSize { get; set; }

    /// <summary>
    /// Gets or sets the total number of records.
    /// </summary>
    public int TotalRecords { get; set; }

    /// <summary>
    /// Gets or sets the total number of available pages.
    /// </summary>
    public int TotalPages { get; set; }

    /// <summary>
    /// Gets whether a previous page is available.
    /// </summary>
    public bool HasPreviousPage => Page > 1;

    /// <summary>
    /// Gets whether a next page is available.
    /// </summary>
    public bool HasNextPage => Page < TotalPages;
}
