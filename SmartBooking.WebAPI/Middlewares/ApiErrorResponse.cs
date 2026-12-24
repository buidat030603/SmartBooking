using System.Text.Json;
using System.Text.Json.Serialization;

namespace SmartBooking.WebAPI.Middlewares;

/// <summary>
/// Format JSON lỗi đồng nhất cho toàn bộ SmartBooking API
/// (dùng chung giữa ExceptionHandlingMiddleware và JwtBearerEvents 401/403).
/// </summary>
public sealed class ApiErrorResponse
{
    public static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public int StatusCode { get; init; }
    public string Error { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public IDictionary<string, string[]>? Errors { get; init; }
    public string TraceId { get; init; } = string.Empty;
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}
