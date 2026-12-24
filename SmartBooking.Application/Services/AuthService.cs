using FluentValidation;
using SmartBooking.Application.DTOs.Auth;
using SmartBooking.Application.Interfaces;
using SmartBooking.Domain.Entities;
using SmartBooking.Domain.Exceptions;

namespace SmartBooking.Application.Services;

public sealed class AuthService : IAuthService
{
    private const string DefaultCustomerRole = "Customer";

    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IValidator<RegisterRequest> _registerValidator;
    private readonly IValidator<LoginRequest> _loginValidator;
    private readonly IValidator<RefreshTokenRequest> _refreshTokenValidator;
    private readonly IValidator<LogoutRequest> _logoutValidator;

    public AuthService(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator,
        IValidator<RegisterRequest> registerValidator,
        IValidator<LoginRequest> loginValidator,
        IValidator<RefreshTokenRequest> refreshTokenValidator,
        IValidator<LogoutRequest> logoutValidator)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
        _registerValidator = registerValidator;
        _loginValidator = loginValidator;
        _refreshTokenValidator = refreshTokenValidator;
        _logoutValidator = logoutValidator;
    }

    public async Task<RegisterResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        // Validate bằng FluentValidation và ném BadRequestException để ExceptionHandlingMiddleware
        // trả về HTTP 400 với format JSON đồng nhất (kèm dictionary lỗi theo từng field).
        var validationResult = await _registerValidator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            ThrowValidationError(validationResult);
        }

        // Chuẩn hóa email về chữ thường + Trim để tránh đăng ký trùng kiểu "A@gmail.com" và "a@gmail.com".
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        if (await _userRepository.EmailExistsAsync(normalizedEmail, cancellationToken))
        {
            throw new ConflictException($"Email '{normalizedEmail}' đã được sử dụng.", "EMAIL_ALREADY_EXISTS");
        }

        // Luôn gán cứng role Customer từ DB (không cho client tự truyền RoleId tránh leo thang đặc quyền / Privilege Escalation).
        var customerRole = await _userRepository.GetRoleByNameAsync(DefaultCustomerRole, cancellationToken)
            ?? throw new NotFoundException($"Không tìm thấy role mặc định '{DefaultCustomerRole}' trong hệ thống.");

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = normalizedEmail,
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim(),
            PasswordHash = _passwordHasher.Hash(request.Password),
            RoleId = customerRole.Id,
            IsActive = true
        };

        await _userRepository.AddUserAsync(user, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        return new RegisterResponse(
            user.Id,
            user.FullName,
            user.Email,
            user.PhoneNumber,
            customerRole.Name,
            user.CreatedAt);
    }

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var validationResult = await _loginValidator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            ThrowValidationError(validationResult);
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _userRepository.GetByEmailWithRoleAsync(normalizedEmail, cancellationToken);

        // Dùng thông báo lỗi chung cho cả sai email lẫn sai mật khẩu để chống User Enumeration.
        if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedException("Email hoặc mật khẩu không chính xác.", "INVALID_CREDENTIALS");
        }

        if (!user.IsActive)
        {
            throw new ForbiddenException("Tài khoản của bạn đã bị khóa.", "ACCOUNT_DISABLED");
        }

        var accessToken = _jwtTokenGenerator.GenerateAccessToken(user, user.Role.Name);
        var refreshToken = _jwtTokenGenerator.GenerateRefreshToken();

        // Lưu Refresh Token xuống DB để hỗ trợ Rotation và thu hồi (Logout) ở Task 8.
        await _userRepository.AddRefreshTokenAsync(new RefreshToken
        {
            UserId = user.Id,
            Token = refreshToken.Token,
            ExpiresAt = refreshToken.ExpiresAt,
            IsRevoked = false
        }, cancellationToken);

        await _userRepository.SaveChangesAsync(cancellationToken);

        return new AuthResponse(
            accessToken.Token,
            accessToken.ExpiresAt,
            refreshToken.Token,
            refreshToken.ExpiresAt,
            new AuthUserDto(
                user.Id,
                user.FullName,
                user.Email,
                user.PhoneNumber,
                user.Role.Name));
    }

    public async Task<AuthResponse> RefreshTokenAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        var validationResult = await _refreshTokenValidator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            ThrowValidationError(validationResult);
        }

        var tokenValue = request.RefreshToken.Trim();
        var storedToken = await _userRepository.GetRefreshTokenWithUserAsync(tokenValue, cancellationToken)
            ?? throw new UnauthorizedException("Refresh token không hợp lệ.", "INVALID_REFRESH_TOKEN");

        var now = DateTime.UtcNow;

        // Reuse Detection: nếu token ĐÃ bị thu hồi mà vẫn bị gửi lại, có thể token đã bị đánh cắp
        // -> thu hồi toàn bộ refresh token đang hoạt động của user này để buộc đăng nhập lại.
        if (storedToken.IsRevoked)
        {
            await _userRepository.RevokeAllActiveRefreshTokensAsync(storedToken.UserId, now, cancellationToken);
            throw new UnauthorizedException(
                "Refresh token đã bị thu hồi. Vui lòng đăng nhập lại.",
                "REFRESH_TOKEN_REVOKED");
        }

        if (storedToken.ExpiresAt <= now)
        {
            throw new UnauthorizedException("Refresh token đã hết hạn. Vui lòng đăng nhập lại.", "REFRESH_TOKEN_EXPIRED");
        }

        if (!storedToken.User.IsActive)
        {
            throw new ForbiddenException("Tài khoản của bạn đã bị khóa.", "ACCOUNT_DISABLED");
        }

        // Rotation chống Race Condition: thu hồi token cũ bằng atomic UPDATE (WHERE Id = @id AND IsRevoked = 0).
        // Nếu affectedRows == 0 tức là có request song song vừa dùng token này -> kích hoạt Reuse Detection.
        var revoked = await _userRepository.TryRevokeRefreshTokenByIdAsync(storedToken.Id, now, cancellationToken);
        if (!revoked)
        {
            await _userRepository.RevokeAllActiveRefreshTokensAsync(storedToken.UserId, now, cancellationToken);
            throw new UnauthorizedException(
                "Refresh token đã được sử dụng. Vui lòng đăng nhập lại.",
                "REFRESH_TOKEN_REUSED");
        }

        var newAccessToken = _jwtTokenGenerator.GenerateAccessToken(storedToken.User, storedToken.User.Role.Name);
        var newRefreshToken = _jwtTokenGenerator.GenerateRefreshToken();

        await _userRepository.AddRefreshTokenAsync(new RefreshToken
        {
            UserId = storedToken.UserId,
            Token = newRefreshToken.Token,
            ExpiresAt = newRefreshToken.ExpiresAt,
            IsRevoked = false
        }, cancellationToken);

        await _userRepository.SaveChangesAsync(cancellationToken);

        return new AuthResponse(
            newAccessToken.Token,
            newAccessToken.ExpiresAt,
            newRefreshToken.Token,
            newRefreshToken.ExpiresAt,
            new AuthUserDto(
                storedToken.User.Id,
                storedToken.User.FullName,
                storedToken.User.Email,
                storedToken.User.PhoneNumber,
                storedToken.User.Role.Name));
    }

    public async Task LogoutAsync(
        LogoutRequest request,
        CancellationToken cancellationToken = default)
    {
        var validationResult = await _logoutValidator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            ThrowValidationError(validationResult);
        }

        var tokenValue = request.RefreshToken.Trim();

        // Idempotent & tối ưu: 1 câu UPDATE trực tiếp, không nạp User/Role lên RAM.
        await _userRepository.RevokeRefreshTokenAsync(tokenValue, DateTime.UtcNow, cancellationToken);
    }

    private static void ThrowValidationError(FluentValidation.Results.ValidationResult validationResult)
    {
        var errors = validationResult.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(
                g => g.Key,
                g => g.Select(e => e.ErrorMessage).Distinct().ToArray());

        throw new BadRequestException("Dữ liệu không hợp lệ.", errors, "VALIDATION_ERROR");
    }
}
