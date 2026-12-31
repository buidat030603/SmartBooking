namespace SmartBooking.Application.DTOs.Branches;

public sealed record CreateBranchRequest(
    string Name,
    string Address,
    string District,
    string? Phone,
    TimeOnly OpenTime,
    TimeOnly CloseTime,
    Guid? ManagerId);
