namespace SmartBooking.Application.DTOs.Auth;

public sealed record AuthUserDto(
    Guid Id,
    string FullName,
    string Email,
    string? PhoneNumber,
    string Role);

/// <summary>
/// Response chuẩn cho Login (Task 7) và Refresh Token Rotation (Task 8).
/// </summary>
public sealed record AuthResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt,
    AuthUserDto User);
