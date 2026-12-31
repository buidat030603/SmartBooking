namespace SmartBooking.Application.DTOs.Courts;

public sealed record PricingRuleResponse(
    int Id,
    int CourtId,
    int? DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    decimal PricePerHour,
    string? Label,
    bool IsActive);
