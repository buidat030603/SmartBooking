namespace SmartBooking.Application.DTOs.PricingRules;

public sealed record UpdatePricingRuleRequest(
    int? DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    decimal PricePerHour,
    string? Label,
    bool IsActive);
