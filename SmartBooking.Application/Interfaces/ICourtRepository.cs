using SmartBooking.Application.Common.Models;
using SmartBooking.Application.DTOs.Courts;
using SmartBooking.Domain.Entities;

namespace SmartBooking.Application.Interfaces;

public interface ICourtRepository
{
    Task<PagedResult<CourtSummaryResponse>> GetPagedAsync(
        CourtQueryParameters query,
        ReadAccessContext access,
        CancellationToken cancellationToken = default);

    Task<CourtDetailResponse?> GetDetailByIdAsync(
        int id,
        ReadAccessContext access,
        CancellationToken cancellationToken = default);

    Task<bool> NameExistsInBranchAsync(
        int branchId,
        string courtName,
        int? excludeCourtId = null,
        CancellationToken cancellationToken = default);

    Task<Court?> GetByIdWithBranchAsNoTrackingAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<Court?> GetByIdWithBranchForUpdateAsync(
        int id,
        CancellationToken cancellationToken = default);

    void SetOriginalRowVersion(Court court, byte[] rowVersion);

    Task AddCourtAsync(Court court, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PricingRuleResponse>> GetPricingRulesByCourtIdAsync(
        int courtId,
        bool includeInactive,
        CancellationToken cancellationToken = default);

    Task<PricingRule?> GetPricingRuleWithCourtAndBranchForUpdateAsync(
        int courtId,
        int ruleId,
        CancellationToken cancellationToken = default);

    Task<bool> HasOverlappingPricingRuleAsync(
        int courtId,
        int? dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        int? excludeRuleId = null,
        CancellationToken cancellationToken = default);

    Task<T> ExecuteWithCourtLockAsync<T>(
        int courtId,
        Func<CancellationToken, Task<T>> action,
        CancellationToken cancellationToken = default);

    Task AddPricingRuleAsync(PricingRule rule, CancellationToken cancellationToken = default);

    void RemovePricingRule(PricingRule rule);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
