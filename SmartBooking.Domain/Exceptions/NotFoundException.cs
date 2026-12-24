namespace SmartBooking.Domain.Exceptions;

/// <summary>
/// Lỗi không tìm thấy tài nguyên (map -> HTTP 404).
/// </summary>
public class NotFoundException : AppException
{
    public NotFoundException(
        string message,
        string errorCode = "NOT_FOUND")
        : base(message, errorCode)
    {
    }

    public NotFoundException(string resourceName, object key)
        : base($"Không tìm thấy {resourceName} với mã '{key}'.", "NOT_FOUND")
    {
    }
}
