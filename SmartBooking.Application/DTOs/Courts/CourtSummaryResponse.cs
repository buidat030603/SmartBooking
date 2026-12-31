namespace SmartBooking.Application.DTOs.Courts;

public sealed record CourtSummaryResponse(
    int Id,
    int BranchId,
    string BranchName,
    string BranchDistrict,
    string Name,
    string SportType,
    decimal BasePricePerHour,
    string Status,
    int ActivePricingRuleCount,
    DateTime CreatedAt);
