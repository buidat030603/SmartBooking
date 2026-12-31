using SmartBooking.Application.Common.Models;
using SmartBooking.Application.DTOs.Courts;
using SmartBooking.Application.DTOs.PricingRules;

namespace SmartBooking.Application.Interfaces;

public interface IPricingRuleService
{
    Task<IReadOnlyList<PricingRuleResponse>> GetByCourtIdAsync(
        int courtId,
        ReadAccessContext access,
        CancellationToken cancellationToken = default);

    Task<PricingRuleResponse> CreateAsync(
        int courtId,
        CreatePricingRuleRequest request,
        Guid currentUserId,
        string currentUserRole,
        CancellationToken cancellationToken = default);

    Task<PricingRuleResponse> UpdateAsync(
        int courtId,
        int ruleId,
        UpdatePricingRuleRequest request,
        Guid currentUserId,
        string currentUserRole,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        int courtId,
        int ruleId,
        Guid currentUserId,
        string currentUserRole,
        CancellationToken cancellationToken = default);
}
