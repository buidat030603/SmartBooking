namespace SmartBooking.Application.DTOs.Courts;

public sealed record CourtDetailResponse(
    int Id,
    int BranchId,
    string BranchName,
    string BranchAddress,
    string BranchDistrict,
    TimeOnly BranchOpenTime,
    TimeOnly BranchCloseTime,
    string Name,
    string SportType,
    decimal BasePricePerHour,
    string Status,
    string RowVersion,
    DateTime CreatedAt,
    IReadOnlyList<PricingRuleResponse> PricingRules);
