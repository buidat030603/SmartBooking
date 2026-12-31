using FluentValidation;
using SmartBooking.Application.Common;
using SmartBooking.Application.Common.Models;
using SmartBooking.Application.DTOs.Courts;
using SmartBooking.Application.DTOs.PricingRules;
using SmartBooking.Application.Interfaces;
using SmartBooking.Domain.Entities;
using SmartBooking.Domain.Enums;
using SmartBooking.Domain.Exceptions;

namespace SmartBooking.Application.Services;

public sealed class PricingRuleService : IPricingRuleService
{
    private const string AdminRole = "Admin";

    private readonly ICourtRepository _courtRepository;
    private readonly IValidator<CreatePricingRuleRequest> _createValidator;
    private readonly IValidator<UpdatePricingRuleRequest> _updateValidator;

    public PricingRuleService(
        ICourtRepository courtRepository,
        IValidator<CreatePricingRuleRequest> createValidator,
        IValidator<UpdatePricingRuleRequest> updateValidator)
    {
        _courtRepository = courtRepository;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<IReadOnlyList<PricingRuleResponse>> GetByCourtIdAsync(
        int courtId,
        ReadAccessContext access,
        CancellationToken cancellationToken = default)
    {
        var court = await _courtRepository.GetByIdWithBranchAsNoTrackingAsync(courtId, cancellationToken)
            ?? throw new NotFoundException("Sân", courtId);

        // Chỉ Admin hoặc đúng Manager của chi nhánh mới được xem bảng giá ẩn / bảng giá của sân ngừng hoạt động.
        var canManageCourt = access.CanManageBranch(court.Branch.ManagerId);
        if (!canManageCourt && (court.Status != CourtStatus.Active || !court.Branch.IsActive))
        {
            throw new NotFoundException("Sân", courtId);
        }

        return await _courtRepository.GetPricingRulesByCourtIdAsync(courtId, includeInactive: canManageCourt, cancellationToken);
    }

    public async Task<PricingRuleResponse> CreateAsync(
        int courtId,
        CreatePricingRuleRequest request,
        Guid currentUserId,
        string currentUserRole,
        CancellationToken cancellationToken = default)
    {
        await ValidationHelper.ValidateAndThrowAsync(_createValidator, request, cancellationToken);

        // Bọc toàn bộ Check-Then-Act trong Transaction có khóa dòng trên sân cha để chống Race Condition chồng chéo khung giờ.
        return await _courtRepository.ExecuteWithCourtLockAsync(
            courtId,
            async ct =>
            {
                var court = await _courtRepository.GetByIdWithBranchAsNoTrackingAsync(courtId, ct)
                    ?? throw new NotFoundException("Sân", courtId);

                EnsureOwnership(court.Branch.ManagerId, currentUserId, currentUserRole);
                EnsureBranchAndCourtActive(court);
                EnsureWithinBranchHours(request.StartTime, request.EndTime, court.Branch.OpenTime, court.Branch.CloseTime);

                if (await _courtRepository.HasOverlappingPricingRuleAsync(
                    courtId,
                    request.DayOfWeek,
                    request.StartTime,
                    request.EndTime,
                    null,
                    ct))
                {
                    throw new ConflictException(
                        "Khung giờ bảng giá bị chồng chéo với một quy tắc giá đang hoạt động khác trên cùng sân và cùng phạm vi ngày.",
                        "PRICING_RULE_OVERLAP");
                }

                var rule = new PricingRule
                {
                    CourtId = courtId,
                    DayOfWeek = request.DayOfWeek,
                    StartTime = request.StartTime,
                    EndTime = request.EndTime,
                    PricePerHour = request.PricePerHour,
                    Label = string.IsNullOrWhiteSpace(request.Label) ? null : request.Label.Trim(),
                    IsActive = true
                };

                await _courtRepository.AddPricingRuleAsync(rule, ct);
                await _courtRepository.SaveChangesAsync(ct);

                return MapToResponse(rule);
            },
            cancellationToken);
    }

    public async Task<PricingRuleResponse> UpdateAsync(
        int courtId,
        int ruleId,
        UpdatePricingRuleRequest request,
        Guid currentUserId,
        string currentUserRole,
        CancellationToken cancellationToken = default)
    {
        await ValidationHelper.ValidateAndThrowAsync(_updateValidator, request, cancellationToken);

        // Bọc đọc + kiểm tra chồng chéo + lưu trong khóa dòng sân cha để chống Race Condition.
        return await _courtRepository.ExecuteWithCourtLockAsync(
            courtId,
            async ct =>
            {
                var rule = await _courtRepository.GetPricingRuleWithCourtAndBranchForUpdateAsync(courtId, ruleId, ct)
                    ?? throw new NotFoundException("Bảng giá", ruleId);

                EnsureOwnership(rule.Court.Branch.ManagerId, currentUserId, currentUserRole);
                EnsureBranchAndCourtActive(rule.Court);
                EnsureWithinBranchHours(request.StartTime, request.EndTime, rule.Court.Branch.OpenTime, rule.Court.Branch.CloseTime);

                // Chỉ kiểm tra chồng chéo khi rule sau cập nhật đang Active; loại trừ chính ruleId này.
                if (request.IsActive && await _courtRepository.HasOverlappingPricingRuleAsync(
                    courtId,
                    request.DayOfWeek,
                    request.StartTime,
                    request.EndTime,
                    rule.Id,
                    ct))
                {
                    throw new ConflictException(
                        "Khung giờ bảng giá bị chồng chéo với một quy tắc giá đang hoạt động khác trên cùng sân và cùng phạm vi ngày.",
                        "PRICING_RULE_OVERLAP");
                }

                rule.DayOfWeek = request.DayOfWeek;
                rule.StartTime = request.StartTime;
                rule.EndTime = request.EndTime;
                rule.PricePerHour = request.PricePerHour;
                rule.Label = string.IsNullOrWhiteSpace(request.Label) ? null : request.Label.Trim();
                rule.IsActive = request.IsActive;

                await _courtRepository.SaveChangesAsync(ct);

                return MapToResponse(rule);
            },
            cancellationToken);
    }

    public async Task DeleteAsync(
        int courtId,
        int ruleId,
        Guid currentUserId,
        string currentUserRole,
        CancellationToken cancellationToken = default)
    {
        var rule = await _courtRepository.GetPricingRuleWithCourtAndBranchForUpdateAsync(courtId, ruleId, cancellationToken)
            ?? throw new NotFoundException("Bảng giá", ruleId);

        EnsureOwnership(rule.Court.Branch.ManagerId, currentUserId, currentUserRole);

        // Có thể xóa cứng PricingRule vì Bookings đã lưu snapshot TotalPrice tại thời điểm đặt sân.
        _courtRepository.RemovePricingRule(rule);
        await _courtRepository.SaveChangesAsync(cancellationToken);
    }

    private static void EnsureOwnership(Guid? branchManagerId, Guid currentUserId, string currentUserRole)
    {
        if (!string.Equals(currentUserRole, AdminRole, StringComparison.OrdinalIgnoreCase) &&
            branchManagerId != currentUserId)
        {
            throw new ForbiddenException("Bạn chỉ có quyền quản lý bảng giá của sân thuộc chi nhánh do mình phụ trách.");
        }
    }

    private static void EnsureBranchAndCourtActive(Court court)
    {
        if (!court.Branch.IsActive)
        {
            throw new BadRequestException(
                "Không thể cấu hình bảng giá cho chi nhánh đã ngừng hoạt động.",
                errorCode: "BRANCH_INACTIVE");
        }

        if (court.Status == CourtStatus.Inactive)
        {
            throw new BadRequestException(
                "Không thể cấu hình bảng giá cho sân đã ngừng hoạt động.",
                errorCode: "COURT_INACTIVE");
        }
    }

    private static void EnsureWithinBranchHours(
        TimeOnly startTime,
        TimeOnly endTime,
        TimeOnly branchOpenTime,
        TimeOnly branchCloseTime)
    {
        if (startTime < branchOpenTime || endTime > branchCloseTime)
        {
            throw new BadRequestException(
                $"Khung giờ bảng giá phải nằm trong giờ mở cửa chi nhánh ({branchOpenTime:HH:mm} - {branchCloseTime:HH:mm}).",
                errorCode: "PRICING_RULE_OUTSIDE_BRANCH_HOURS");
        }
    }

    private static PricingRuleResponse MapToResponse(PricingRule rule) =>
        new(
            rule.Id,
            rule.CourtId,
            rule.DayOfWeek,
            rule.StartTime,
            rule.EndTime,
            rule.PricePerHour,
            rule.Label,
            rule.IsActive);
}
