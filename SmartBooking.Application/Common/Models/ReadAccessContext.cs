namespace SmartBooking.Application.Common.Models;

/// <summary>
/// Ngữ cảnh phân quyền đọc dữ liệu giúp tách biệt rõ phạm vi xem giữa Anonymous/Customer, Manager (chỉ chi nhánh mình quản lý) và Admin.
/// </summary>
public sealed record ReadAccessContext(bool IsAdmin, Guid? ManagerId)
{
    public static ReadAccessContext Public { get; } = new(false, null);
    public static ReadAccessContext Admin { get; } = new(true, null);

    public bool CanManageBranch(Guid? branchManagerId) =>
        IsAdmin || (ManagerId.HasValue && branchManagerId.HasValue && branchManagerId.Value == ManagerId.Value);
}
