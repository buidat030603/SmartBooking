namespace SmartBooking.Application.DTOs.PricingRules;

public sealed record CreatePricingRuleRequest(
    int? DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    decimal PricePerHour,
    string? Label);
