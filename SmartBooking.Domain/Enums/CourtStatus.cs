namespace SmartBooking.Domain.Enums;

/// <summary>
/// Trạng thái hoạt động của sân (khớp CHECK constraint CK_Courts_Status trên SQL Server).
/// </summary>
public enum CourtStatus
{
    Active,
    Maintenance,
    Inactive
}
