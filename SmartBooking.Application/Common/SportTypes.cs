namespace SmartBooking.Application.Common;

/// <summary>
/// Danh mục các môn thể thao được hệ thống hỗ trợ (khớp dữ liệu seed và bộ lọc ?sportType=).
/// </summary>
public static class SportTypes
{
    public static readonly IReadOnlyList<string> All =
    [
        "Badminton",
        "Football",
        "Pickleball"
    ];

    public static bool IsValid(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var trimmed = value.Trim();
        return All.Any(s => string.Equals(s, trimmed, StringComparison.OrdinalIgnoreCase));
    }

    public static string Normalize(string value)
    {
        var trimmed = value.Trim();
        return All.FirstOrDefault(s => string.Equals(s, trimmed, StringComparison.OrdinalIgnoreCase))
            ?? trimmed;
    }
}
