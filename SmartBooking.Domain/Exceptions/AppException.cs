namespace SmartBooking.Domain.Exceptions;

/// <summary>
/// Base exception cho toàn bộ lỗi nghiệp vụ trong SmartBooking.
/// Không chứa HTTP StatusCode ở tầng Domain để giữ Domain độc lập với ASP.NET Core;
/// việc ánh xạ sang 400/401/403/404/409 được thực hiện ở ExceptionHandlingMiddleware (WebAPI).
/// </summary>
public abstract class AppException : Exception
{
    public string ErrorCode { get; }

    protected AppException(string message, string errorCode) : base(message)
    {
        ErrorCode = errorCode;
    }

    protected AppException(string message, string errorCode, Exception innerException)
        : base(message, innerException)
    {
        ErrorCode = errorCode;
    }
}
