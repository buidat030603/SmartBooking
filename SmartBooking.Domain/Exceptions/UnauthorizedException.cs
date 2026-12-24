namespace SmartBooking.Domain.Exceptions;

/// <summary>
/// Lỗi chưa xác thực hoặc token không hợp lệ / hết hạn (map -> HTTP 401).
/// </summary>
public class UnauthorizedException : AppException
{
    public UnauthorizedException(
        string message = "Bạn chưa đăng nhập hoặc phiên đăng nhập đã hết hạn.",
        string errorCode = "UNAUTHORIZED")
        : base(message, errorCode)
    {
    }
}
