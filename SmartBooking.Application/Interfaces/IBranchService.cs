using SmartBooking.Application.Common.Models;
using SmartBooking.Application.DTOs.Branches;

namespace SmartBooking.Application.Interfaces;

public interface IBranchService
{
    Task<IReadOnlyList<BranchResponse>> GetAllAsync(
        string? district,
        bool includeInactive,
        ReadAccessContext access,
        CancellationToken cancellationToken = default);
    Task<BranchResponse> GetByIdAsync(
        int id,
        ReadAccessContext access,
        CancellationToken cancellationToken = default);
    Task<BranchResponse> CreateAsync(CreateBranchRequest request, CancellationToken cancellationToken = default);
    Task<BranchResponse> UpdateAsync(int id, UpdateBranchRequest request, Guid currentUserId, string currentUserRole, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
