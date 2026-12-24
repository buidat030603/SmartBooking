namespace SmartBooking.Application.DTOs.Auth;

/// <summary>
/// DTO trả về sau khi đăng ký thành công.
/// Không bao giờ trả PasswordHash ra ngoài API để tránh lộ hash nhạy cảm.
/// </summary>
public sealed record RegisterResponse(
    Guid Id,
    string FullName,
    string Email,
    string? PhoneNumber,
    string Role,
    DateTime CreatedAt);
