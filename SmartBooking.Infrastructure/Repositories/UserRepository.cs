using Microsoft.EntityFrameworkCore;
using SmartBooking.Application.Interfaces;
using SmartBooking.Domain.Entities;
using SmartBooking.Infrastructure.Persistence;

namespace SmartBooking.Infrastructure.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly AppDbContext _context;

    public UserRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken = default)
    {
        // AsNoTracking() không cần vì AnyAsync() chỉ trả bool (không nạp entity vào Change Tracker).
        return await _context.Users
            .AnyAsync(u => u.Email == normalizedEmail, cancellationToken);
    }

    public async Task<User?> GetByEmailWithRoleAsync(string normalizedEmail, CancellationToken cancellationToken = default)
    {
        // Dùng AsNoTracking() khi Login vì không cập nhật entity User; tránh N+1 bằng Include(u => u.Role).
        return await _context.Users
            .AsNoTracking()
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);
    }

    public async Task<User?> GetByIdWithRoleAsNoTrackingAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .AsNoTracking()
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
    }

    public async Task<User?> GetByIdWithRoleForUpdateAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        // Có tracking để EF Core phát hiện thay đổi FullName/PhoneNumber/UpdatedAt khi SaveChangesAsync().
        return await _context.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
    }

    public async Task<User?> GetByIdForUpdateAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        // Không cần Include(Role) khi đổi mật khẩu để tránh JOIN thừa.
        return await _context.Users
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
    }

    public async Task<Role?> GetRoleByNameAsync(string roleName, CancellationToken cancellationToken = default)
    {
        // Dùng AsNoTracking() vì chỉ cần đọc Role.Id và Role.Name, không sửa bảng Roles.
        return await _context.Roles
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Name == roleName, cancellationToken);
    }

    public async Task AddUserAsync(User user, CancellationToken cancellationToken = default)
    {
        await _context.Users.AddAsync(user, cancellationToken);
    }

    public async Task AddRefreshTokenAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default)
    {
        await _context.RefreshTokens.AddAsync(refreshToken, cancellationToken);
    }

    public async Task<RefreshToken?> GetRefreshTokenWithUserAsync(string token, CancellationToken cancellationToken = default)
    {
        // Dùng AsNoTracking() vì việc thu hồi token được thực hiện bằng atomic ExecuteUpdateAsync bên dưới.
        return await _context.RefreshTokens
            .AsNoTracking()
            .Include(rt => rt.User)
            .ThenInclude(u => u.Role)
            .FirstOrDefaultAsync(rt => rt.Token == token, cancellationToken);
    }

    public async Task<bool> TryRevokeRefreshTokenByIdAsync(Guid refreshTokenId, DateTime revokedAt, CancellationToken cancellationToken = default)
    {
        // Atomic conditional UPDATE (WHERE Id = @id AND IsRevoked = 0):
        // chống Race Condition khi 2 request gửi cùng 1 RefreshToken đồng thời -> chỉ 1 request nhận affectedRows == 1.
        var affectedRows = await _context.RefreshTokens
            .Where(rt => rt.Id == refreshTokenId && !rt.IsRevoked)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(rt => rt.IsRevoked, true)
                .SetProperty(rt => rt.RevokedAt, revokedAt),
                cancellationToken);

        return affectedRows > 0;
    }

    public async Task RevokeRefreshTokenAsync(string token, DateTime revokedAt, CancellationToken cancellationToken = default)
    {
        // 1 câu UPDATE duy nhất cho Logout, không SELECT, không JOIN Users/Roles.
        await _context.RefreshTokens
            .Where(rt => rt.Token == token && !rt.IsRevoked)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(rt => rt.IsRevoked, true)
                .SetProperty(rt => rt.RevokedAt, revokedAt),
                cancellationToken);
    }

    public async Task RevokeAllActiveRefreshTokensAsync(Guid userId, DateTime revokedAt, CancellationToken cancellationToken = default)
    {
        // ExecuteUpdateAsync cập nhật trực tiếp 1 câu SQL, không phải nạp toàn bộ token cũ lên RAM.
        await _context.RefreshTokens
            .Where(rt => rt.UserId == userId && !rt.IsRevoked)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(rt => rt.IsRevoked, true)
                .SetProperty(rt => rt.RevokedAt, revokedAt),
                cancellationToken);
    }

    public async Task SaveChangesAndRevokeAllRefreshTokensAsync(
        Guid userId,
        DateTime revokedAt,
        CancellationToken cancellationToken = default)
    {
        // Bọc cập nhật mật khẩu và thu hồi toàn bộ Refresh Token trong 1 Transaction (all-or-nothing)
        // để tránh trường hợp mật khẩu đã đổi nhưng phiên đăng nhập cũ chưa bị thu hồi khi xảy ra lỗi giữa chừng.
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        await _context.RefreshTokens
            .Where(rt => rt.UserId == userId && !rt.IsRevoked)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(rt => rt.IsRevoked, true)
                .SetProperty(rt => rt.RevokedAt, revokedAt),
                cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}
