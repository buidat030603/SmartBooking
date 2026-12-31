using SmartBooking.Domain.Entities;

namespace SmartBooking.Application.Interfaces;

public interface IUserRepository
{
    Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailWithRoleAsync(string normalizedEmail, CancellationToken cancellationToken = default);
    Task<User?> GetByIdWithRoleAsNoTrackingAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<User?> GetByIdWithRoleForUpdateAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<User?> GetByIdForUpdateAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Role?> GetRoleByNameAsync(string roleName, CancellationToken cancellationToken = default);
    Task AddUserAsync(User user, CancellationToken cancellationToken = default);
    Task AddRefreshTokenAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default);
    Task<RefreshToken?> GetRefreshTokenWithUserAsync(string token, CancellationToken cancellationToken = default);
    Task<bool> TryRevokeRefreshTokenByIdAsync(Guid refreshTokenId, DateTime revokedAt, CancellationToken cancellationToken = default);
    Task RevokeRefreshTokenAsync(string token, DateTime revokedAt, CancellationToken cancellationToken = default);
    Task RevokeAllActiveRefreshTokensAsync(Guid userId, DateTime revokedAt, CancellationToken cancellationToken = default);
    Task SaveChangesAndRevokeAllRefreshTokensAsync(Guid userId, DateTime revokedAt, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
