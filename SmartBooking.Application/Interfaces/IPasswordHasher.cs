namespace SmartBooking.Application.Interfaces;

/// <summary>
/// Abstraction cho việc băm/kiểm tra mật khẩu để tầng Application không phụ thuộc trực tiếp vào thư viện BCrypt.
/// </summary>
public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}
