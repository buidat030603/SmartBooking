namespace SmartBooking.Domain.Exceptions;

/// <summary>
/// Lỗi đã xác thực nhưng không đủ quyền truy cập tài nguyên (map -> HTTP 403).
/// </summary>
public class ForbiddenException : AppException
{
    public ForbiddenException(
        string message = "Bạn không có quyền thực hiện thao tác này.",
        string errorCode = "FORBIDDEN")
        : base(message, errorCode)
    {
    }
}
