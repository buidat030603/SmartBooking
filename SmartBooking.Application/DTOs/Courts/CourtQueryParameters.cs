using SmartBooking.Domain.Enums;

namespace SmartBooking.Application.DTOs.Courts;

public sealed class CourtQueryParameters
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 10;
    public const int MaxPageSize = 50;

    public int? BranchId { get; init; }
    public string? District { get; init; }
    public string? SportType { get; init; }
    public string? Search { get; init; }
    public decimal? MinPrice { get; init; }
    public decimal? MaxPrice { get; init; }
    public CourtStatus? Status { get; init; }
    public string? SortBy { get; init; }
    public int Page { get; init; } = DefaultPage;
    public int PageSize { get; init; } = DefaultPageSize;
}
