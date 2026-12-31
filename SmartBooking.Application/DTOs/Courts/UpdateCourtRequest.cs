using SmartBooking.Domain.Enums;

namespace SmartBooking.Application.DTOs.Courts;

public sealed record UpdateCourtRequest(
    string Name,
    string SportType,
    decimal BasePricePerHour,
    CourtStatus Status,
    string RowVersion);
