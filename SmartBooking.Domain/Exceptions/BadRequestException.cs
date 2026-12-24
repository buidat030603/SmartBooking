namespace SmartBooking.Domain.Exceptions;

/// <summary>
/// Lỗi dữ liệu đầu vào hoặc quy tắc nghiệp vụ không hợp lệ (map -> HTTP 400).
/// </summary>
public class BadRequestException : AppException
{
    public IDictionary<string, string[]>? Errors { get; }

    public BadRequestException(
        string message,
        IDictionary<string, string[]>? errors = null,
        string errorCode = "BAD_REQUEST")
        : base(message, errorCode)
    {
        Errors = errors;
    }
}
