using FluentValidation;
using SmartBooking.Application.Common;
using SmartBooking.Application.Common.Models;
using SmartBooking.Application.DTOs.Branches;
using SmartBooking.Application.Interfaces;
using SmartBooking.Domain.Entities;
using SmartBooking.Domain.Exceptions;

namespace SmartBooking.Application.Services;

public sealed class BranchService : IBranchService
{
    private const string AdminRole = "Admin";
    private const string ManagerRole = "Manager";

    private readonly IBranchRepository _branchRepository;
    private readonly IUserRepository _userRepository;
    private readonly IValidator<CreateBranchRequest> _createValidator;
    private readonly IValidator<UpdateBranchRequest> _updateValidator;

    public BranchService(
        IBranchRepository branchRepository,
        IUserRepository userRepository,
        IValidator<CreateBranchRequest> createValidator,
        IValidator<UpdateBranchRequest> updateValidator)
    {
        _branchRepository = branchRepository;
        _userRepository = userRepository;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public Task<IReadOnlyList<BranchResponse>> GetAllAsync(
        string? district,
        bool includeInactive,
        ReadAccessContext access,
        CancellationToken cancellationToken = default)
    {
        return _branchRepository.GetAllAsync(district?.Trim(), includeInactive, access, cancellationToken);
    }

    public async Task<BranchResponse> GetByIdAsync(
        int id,
        ReadAccessContext access,
        CancellationToken cancellationToken = default)
    {
        return await _branchRepository.GetDetailByIdAsync(id, access, cancellationToken)
            ?? throw new NotFoundException("Chi nhánh", id);
    }

    public async Task<BranchResponse> CreateAsync(
        CreateBranchRequest request,
        CancellationToken cancellationToken = default)
    {
        await ValidationHelper.ValidateAndThrowAsync(_createValidator, request, cancellationToken);

        if (request.ManagerId.HasValue)
        {
            await EnsureValidManagerAsync(request.ManagerId.Value, cancellationToken);
        }

        var branch = new Branch
        {
            Name = request.Name.Trim(),
            Address = request.Address.Trim(),
            District = request.District.Trim(),
            Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
            OpenTime = request.OpenTime,
            CloseTime = request.CloseTime,
            ManagerId = request.ManagerId,
            IsActive = true
        };

        await _branchRepository.AddAsync(branch, cancellationToken);
        await _branchRepository.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(branch.Id, ReadAccessContext.Admin, cancellationToken);
    }

    public async Task<BranchResponse> UpdateAsync(
        int id,
        UpdateBranchRequest request,
        Guid currentUserId,
        string currentUserRole,
        CancellationToken cancellationToken = default)
    {
        await ValidationHelper.ValidateAndThrowAsync(_updateValidator, request, cancellationToken);

        var branch = await _branchRepository.GetByIdForUpdateAsync(id, cancellationToken)
            ?? throw new NotFoundException("Chi nhánh", id);

        var isAdmin = string.Equals(currentUserRole, AdminRole, StringComparison.OrdinalIgnoreCase);

        // Chống IDOR: Manager chỉ được sửa chi nhánh đang hoạt động do chính mình quản lý.
        if (!isAdmin)
        {
            if (branch.ManagerId != currentUserId)
            {
                throw new ForbiddenException("Bạn chỉ có quyền cập nhật chi nhánh do mình quản lý.");
            }

            if (!branch.IsActive)
            {
                throw new BadRequestException(
                    "Không thể cập nhật chi nhánh đã ngừng hoạt động.",
                    errorCode: "BRANCH_INACTIVE");
            }

            // Nếu Manager bỏ trống ManagerId (null) thì giữ nguyên ManagerId cũ, chỉ chặn khi cố tình gửi ManagerId khác.
            if ((request.ManagerId.HasValue && request.ManagerId.Value != branch.ManagerId) ||
                (request.IsActive.HasValue && request.IsActive.Value != branch.IsActive))
            {
                throw new ForbiddenException("Chỉ Admin mới có quyền thay đổi người quản lý hoặc trạng thái chi nhánh.");
            }
        }
        else
        {
            if (request.ManagerId.HasValue && request.ManagerId != branch.ManagerId)
            {
                await EnsureValidManagerAsync(request.ManagerId.Value, cancellationToken);
            }

            branch.ManagerId = request.ManagerId;
            if (request.IsActive.HasValue)
            {
                branch.IsActive = request.IsActive.Value;
            }
        }

        // Nếu thu hẹp giờ hoạt động, đảm bảo không có PricingRule đang hoạt động nào bị lọt ra ngoài khung giờ mới.
        if (request.OpenTime > branch.OpenTime || request.CloseTime < branch.CloseTime)
        {
            var hasOutOfRangeRules = await _branchRepository.HasActivePricingRulesOutsideHoursAsync(
                branch.Id,
                request.OpenTime,
                request.CloseTime,
                cancellationToken);

            if (hasOutOfRangeRules)
            {
                throw new ConflictException(
                    "Không thể thu hẹp giờ hoạt động vì vẫn còn bảng giá đang hoạt động nằm ngoài khung giờ mới.",
                    "BRANCH_HOURS_CONFLICT_PRICING_RULES");
            }
        }

        branch.Name = request.Name.Trim();
        branch.Address = request.Address.Trim();
        branch.District = request.District.Trim();
        branch.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        branch.OpenTime = request.OpenTime;
        branch.CloseTime = request.CloseTime;

        await _branchRepository.SaveChangesAsync(cancellationToken);

        var access = isAdmin
            ? ReadAccessContext.Admin
            : new ReadAccessContext(IsAdmin: false, ManagerId: currentUserId);

        return await GetByIdAsync(branch.Id, access, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var branch = await _branchRepository.GetByIdForUpdateAsync(id, cancellationToken)
            ?? throw new NotFoundException("Chi nhánh", id);

        // Soft Delete (IsActive = false) thay vì xóa cứng để bảo toàn lịch sử Courts/Bookings (ON DELETE RESTRICT).
        if (!branch.IsActive)
        {
            return;
        }

        branch.IsActive = false;
        await _branchRepository.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureValidManagerAsync(Guid managerId, CancellationToken cancellationToken)
    {
        var manager = await _userRepository.GetByIdWithRoleAsNoTrackingAsync(managerId, cancellationToken)
            ?? throw new NotFoundException("Quản lý chi nhánh", managerId);

        if (!manager.IsActive)
        {
            throw new BadRequestException("Tài khoản quản lý đang bị khóa.", errorCode: "MANAGER_INACTIVE");
        }

        if (!string.Equals(manager.Role.Name, ManagerRole, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(manager.Role.Name, AdminRole, StringComparison.OrdinalIgnoreCase))
        {
            throw new BadRequestException(
                "Người được gán quản lý chi nhánh phải có role Manager hoặc Admin.",
                errorCode: "INVALID_MANAGER_ROLE");
        }
    }
}
