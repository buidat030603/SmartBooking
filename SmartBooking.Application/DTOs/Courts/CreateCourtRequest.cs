namespace SmartBooking.Application.DTOs.Courts;

public sealed record CreateCourtRequest(
    int BranchId,
    string Name,
    string SportType,
    decimal BasePricePerHour);
