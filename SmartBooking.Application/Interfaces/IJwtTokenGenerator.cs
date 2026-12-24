using SmartBooking.Domain.Entities;

namespace SmartBooking.Application.Interfaces;

public sealed record GeneratedToken(string Token, DateTime ExpiresAt);

public interface IJwtTokenGenerator
{
    GeneratedToken GenerateAccessToken(User user, string roleName);
    GeneratedToken GenerateRefreshToken();
}
