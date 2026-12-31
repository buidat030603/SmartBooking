using SmartBooking.Application.DTOs.Users;

namespace SmartBooking.Application.Interfaces;

public interface IUserService
{
    Task<UserProfileResponse> GetMyProfileAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserProfileResponse> UpdateMyProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken = default);
}
