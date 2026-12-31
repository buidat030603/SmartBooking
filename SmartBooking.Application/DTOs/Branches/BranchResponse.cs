namespace SmartBooking.Application.DTOs.Branches;

public sealed record BranchResponse(
    int Id,
    string Name,
    string Address,
    string District,
    string? Phone,
    TimeOnly OpenTime,
    TimeOnly CloseTime,
    Guid? ManagerId,
    string? ManagerName,
    bool IsActive,
    int CourtCount,
    DateTime CreatedAt);
