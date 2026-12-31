using FluentValidation;
using SmartBooking.Application.Common;
using SmartBooking.Application.DTOs.Users;
using SmartBooking.Application.Interfaces;
using SmartBooking.Domain.Entities;
using SmartBooking.Domain.Exceptions;

namespace SmartBooking.Application.Services;

public sealed class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IValidator<UpdateProfileRequest> _updateProfileValidator;
    private readonly IValidator<ChangePasswordRequest> _changePasswordValidator;

    public UserService(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IValidator<UpdateProfileRequest> updateProfileValidator,
        IValidator<ChangePasswordRequest> changePasswordValidator)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _updateProfileValidator = updateProfileValidator;
        _changePasswordValidator = changePasswordValidator;
    }

    public async Task<UserProfileResponse> GetMyProfileAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdWithRoleAsNoTrackingAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Người dùng", userId);

        EnsureUserActive(user);

        return MapToProfileResponse(user);
    }

    public async Task<UserProfileResponse> UpdateMyProfileAsync(
        Guid userId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        await ValidationHelper.ValidateAndThrowAsync(_updateProfileValidator, request, cancellationToken);

        var user = await _userRepository.GetByIdWithRoleForUpdateAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Người dùng", userId);

        EnsureUserActive(user);

        // Chỉ cho cập nhật FullName và PhoneNumber; không bao giờ cho phép tự đổi Email/RoleId/IsActive.
        user.FullName = request.FullName.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
        user.UpdatedAt = DateTime.UtcNow;

        await _userRepository.SaveChangesAsync(cancellationToken);

        return MapToProfileResponse(user);
    }

    public async Task ChangePasswordAsync(
        Guid userId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        await ValidationHelper.ValidateAndThrowAsync(_changePasswordValidator, request, cancellationToken);

        var user = await _userRepository.GetByIdForUpdateAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Người dùng", userId);

        EnsureUserActive(user);

        // Trả 400 thay vì 401 khi sai mật khẩu cũ để frontend phân biệt với lỗi hết hạn JWT Access Token.
        if (!_passwordHasher.Verify(request.CurrentPassword, user.PasswordHash))
        {
            throw new BadRequestException("Mật khẩu hiện tại không chính xác.", errorCode: "INVALID_CURRENT_PASSWORD");
        }

        var now = DateTime.UtcNow;
        user.PasswordHash = _passwordHasher.Hash(request.NewPassword);
        user.UpdatedAt = now;

        // Đổi mật khẩu và thu hồi toàn bộ Refresh Token trong cùng 1 Transaction để đảm bảo tính nguyên tử.
        await _userRepository.SaveChangesAndRevokeAllRefreshTokensAsync(userId, now, cancellationToken);
    }

    private static void EnsureUserActive(User user)
    {
        // JWT là stateless nên cần kiểm tra lại IsActive trong DB để chặn ngay tài khoản đã bị Admin khóa.
        if (!user.IsActive)
        {
            throw new ForbiddenException("Tài khoản của bạn đã bị khóa.", "ACCOUNT_DISABLED");
        }
    }

    private static UserProfileResponse MapToProfileResponse(User user) =>
        new(
            user.Id,
            user.FullName,
            user.Email,
            user.PhoneNumber,
            user.Role.Name,
            user.IsActive,
            user.CreatedAt,
            user.UpdatedAt);
}
