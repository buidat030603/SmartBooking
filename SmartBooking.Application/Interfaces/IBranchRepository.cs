using SmartBooking.Application.Common.Models;
using SmartBooking.Application.DTOs.Branches;
using SmartBooking.Domain.Entities;

namespace SmartBooking.Application.Interfaces;

public interface IBranchRepository
{
    Task<IReadOnlyList<BranchResponse>> GetAllAsync(
        string? district,
        bool includeInactive,
        ReadAccessContext access,
        CancellationToken cancellationToken = default);
    Task<BranchResponse?> GetDetailByIdAsync(
        int id,
        ReadAccessContext access,
        CancellationToken cancellationToken = default);
    Task<bool> HasActivePricingRulesOutsideHoursAsync(
        int branchId,
        TimeOnly openTime,
        TimeOnly closeTime,
        CancellationToken cancellationToken = default);
    Task<Branch?> GetByIdAsNoTrackingAsync(int id, CancellationToken cancellationToken = default);
    Task<Branch?> GetByIdForUpdateAsync(int id, CancellationToken cancellationToken = default);
    Task AddAsync(Branch branch, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
