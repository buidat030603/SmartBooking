namespace SmartBooking.Domain.Exceptions;

/// <summary>
/// Lỗi xung đột dữ liệu: trùng email, trùng khung giờ đặt sân, hoặc xung đột đồng thời (map -> HTTP 409).
/// </summary>
public class ConflictException : AppException
{
    public ConflictException(
        string message,
        string errorCode = "CONFLICT")
        : base(message, errorCode)
    {
    }
}
