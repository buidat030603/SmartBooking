using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SmartBooking.Domain.Exceptions;

namespace SmartBooking.WebAPI.Middlewares;

/// <summary>
/// Middleware xử lý lỗi tập trung (Global Exception Handling).
/// Đặt đầu HTTP pipeline để bắt mọi exception từ Controllers/Services phía sau,
/// ghi log có cấu trúc qua Serilog và trả JSON lỗi đồng nhất cho client.
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private const int SqlUniqueIndexViolation = 2601;
    private const int SqlUniqueConstraintViolation = 2627;

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        // Nếu response đã bắt đầu gửi (headers đã commit) thì không thể ghi đè StatusCode/body nữa.
        if (context.Response.HasStarted)
        {
            _logger.LogWarning(
                exception,
                "Response đã bắt đầu gửi nên không thể xử lý lỗi tập trung. TraceId: {TraceId}",
                context.TraceIdentifier);
            throw exception;
        }

        var (statusCode, errorCode, message, errors) = MapException(exception);

        // Lỗi 4xx là lỗi nghiệp vụ/client dự kiến -> log Warning (tránh spam ERROR alert);
        // Lỗi 5xx là lỗi hệ thống bất ngờ -> log Error kèm full stack trace để điều tra.
        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(
                exception,
                "Unhandled exception ({StatusCode} {ErrorCode}) at {Method} {Path}. TraceId: {TraceId}",
                statusCode,
                errorCode,
                context.Request.Method,
                context.Request.Path,
                context.TraceIdentifier);
        }
        else
        {
            _logger.LogWarning(
                "Handled exception ({StatusCode} {ErrorCode}) at {Method} {Path}: {Message}. TraceId: {TraceId}",
                statusCode,
                errorCode,
                context.Request.Method,
                context.Request.Path,
                exception.Message,
                context.TraceIdentifier);
        }

        var response = new ApiErrorResponse
        {
            StatusCode = statusCode,
            Error = errorCode,
            Message = message,
            Errors = errors,
            TraceId = context.TraceIdentifier,
            Timestamp = DateTime.UtcNow
        };

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";

        await context.Response.WriteAsync(JsonSerializer.Serialize(response, ApiErrorResponse.SerializerOptions));
    }

    private (int StatusCode, string ErrorCode, string Message, IDictionary<string, string[]>? Errors) MapException(Exception exception)
    {
        return exception switch
        {
            BadRequestException ex => (
                StatusCodes.Status400BadRequest,
                ex.ErrorCode,
                ex.Message,
                ex.Errors),

            UnauthorizedException ex => (
                StatusCodes.Status401Unauthorized,
                ex.ErrorCode,
                ex.Message,
                null),

            UnauthorizedAccessException => (
                StatusCodes.Status401Unauthorized,
                "UNAUTHORIZED",
                "Bạn chưa đăng nhập hoặc phiên đăng nhập đã hết hạn.",
                null),

            ForbiddenException ex => (
                StatusCodes.Status403Forbidden,
                ex.ErrorCode,
                ex.Message,
                null),

            NotFoundException ex => (
                StatusCodes.Status404NotFound,
                ex.ErrorCode,
                ex.Message,
                null),

            ConflictException ex => (
                StatusCodes.Status409Conflict,
                ex.ErrorCode,
                ex.Message,
                null),

            // Optimistic Concurrency (ROWVERSION) khi 2 request cùng sửa 1 Court/Booking.
            DbUpdateConcurrencyException => (
                StatusCodes.Status409Conflict,
                "CONCURRENCY_CONFLICT",
                "Dữ liệu đã được cập nhật bởi một thao tác khác. Vui lòng tải lại và thử lại.",
                null),

            // Unique Index / Unique Constraint violation (VD: 2 request đăng ký trùng Email,
            // trùng tên sân UQ_Courts_BranchId_Name, hoặc thanh toán trùng UQ_Payments_BookingId).
            DbUpdateException ex when IsUniqueConstraintViolation(ex) => (
                StatusCodes.Status409Conflict,
                "DUPLICATE_RESOURCE",
                "Dữ liệu đã tồn tại và vi phạm ràng buộc duy nhất.",
                null),

            // Ẩn chi tiết nội bộ/stack trace trên Production để tránh lộ cấu trúc hệ thống hoặc SQL.
            _ => (
                StatusCodes.Status500InternalServerError,
                "INTERNAL_SERVER_ERROR",
                _environment.IsDevelopment()
                    ? $"Đã xảy ra lỗi hệ thống: {exception.Message}"
                    : "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau.",
                null)
        };
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        return exception.InnerException is SqlException sqlEx &&
               (sqlEx.Number == SqlUniqueIndexViolation || sqlEx.Number == SqlUniqueConstraintViolation);
    }
}
