using SmartBooking.Application.Common.Models;
using SmartBooking.Application.DTOs.Courts;

namespace SmartBooking.Application.Interfaces;

public interface ICourtService
{
    Task<PagedResult<CourtSummaryResponse>> GetPagedAsync(
        CourtQueryParameters query,
        ReadAccessContext access,
        CancellationToken cancellationToken = default);

    Task<CourtDetailResponse> GetByIdAsync(
        int id,
        ReadAccessContext access,
        CancellationToken cancellationToken = default);

    Task<CourtDetailResponse> CreateAsync(
        CreateCourtRequest request,
        Guid currentUserId,
        string currentUserRole,
        CancellationToken cancellationToken = default);

    Task<CourtDetailResponse> UpdateAsync(
        int id,
        UpdateCourtRequest request,
        Guid currentUserId,
        string currentUserRole,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        int id,
        Guid currentUserId,
        string currentUserRole,
        CancellationToken cancellationToken = default);
}
