using SmartBooking.Application.Interfaces;

namespace SmartBooking.Infrastructure.Security;

/// <summary>
/// Cài đặt IPasswordHasher bằng BCrypt (tự sinh random salt cho từng mật khẩu).
/// WorkFactor = 11 cân bằng giữa bảo mật brute-force và thời gian phản hồi API (~100-200ms).
/// </summary>
public sealed class PasswordHasher : IPasswordHasher
{
    private const int WorkFactor = 11;

    public string Hash(string password)
        => BCrypt.Net.BCrypt.HashPassword(password, workFactor: WorkFactor);

    public bool Verify(string password, string passwordHash)
        => BCrypt.Net.BCrypt.Verify(password, passwordHash);
}
