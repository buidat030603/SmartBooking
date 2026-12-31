using FluentValidation;
using SmartBooking.Application.Common;
using SmartBooking.Application.Common.Models;
using SmartBooking.Application.DTOs.Courts;
using SmartBooking.Application.Interfaces;
using SmartBooking.Domain.Entities;
using SmartBooking.Domain.Enums;
using SmartBooking.Domain.Exceptions;

namespace SmartBooking.Application.Services;

public sealed class CourtService : ICourtService
{
    private const string AdminRole = "Admin";

    private readonly ICourtRepository _courtRepository;
    private readonly IBranchRepository _branchRepository;
    private readonly IValidator<CourtQueryParameters> _queryValidator;
    private readonly IValidator<CreateCourtRequest> _createValidator;
    private readonly IValidator<UpdateCourtRequest> _updateValidator;

    public CourtService(
        ICourtRepository courtRepository,
        IBranchRepository branchRepository,
        IValidator<CourtQueryParameters> queryValidator,
        IValidator<CreateCourtRequest> createValidator,
        IValidator<UpdateCourtRequest> updateValidator)
    {
        _courtRepository = courtRepository;
        _branchRepository = branchRepository;
        _queryValidator = queryValidator;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<PagedResult<CourtSummaryResponse>> GetPagedAsync(
        CourtQueryParameters query,
        ReadAccessContext access,
        CancellationToken cancellationToken = default)
    {
        await ValidationHelper.ValidateAndThrowAsync(_queryValidator, query, cancellationToken);
        return await _courtRepository.GetPagedAsync(query, access, cancellationToken);
    }

    public async Task<CourtDetailResponse> GetByIdAsync(
        int id,
        ReadAccessContext access,
        CancellationToken cancellationToken = default)
    {
        return await _courtRepository.GetDetailByIdAsync(id, access, cancellationToken)
            ?? throw new NotFoundException("Sân", id);
    }

    public async Task<CourtDetailResponse> CreateAsync(
        CreateCourtRequest request,
        Guid currentUserId,
        string currentUserRole,
        CancellationToken cancellationToken = default)
    {
        await ValidationHelper.ValidateAndThrowAsync(_createValidator, request, cancellationToken);

        var branch = await _branchRepository.GetByIdAsNoTrackingAsync(request.BranchId, cancellationToken)
            ?? throw new NotFoundException("Chi nhánh", request.BranchId);

        if (!branch.IsActive)
        {
            throw new BadRequestException(
                "Không thể thêm sân vào chi nhánh đã ngừng hoạt động.",
                errorCode: "BRANCH_INACTIVE");
        }

        EnsureOwnership(branch.ManagerId, currentUserId, currentUserRole);

        var courtName = request.Name.Trim();
        if (await _courtRepository.NameExistsInBranchAsync(request.BranchId, courtName, null, cancellationToken))
        {
            throw new ConflictException(
                $"Tên sân '{courtName}' đã tồn tại trong chi nhánh này.",
                "COURT_NAME_ALREADY_EXISTS");
        }

        var court = new Court
        {
            BranchId = request.BranchId,
            Name = courtName,
            SportType = SportTypes.Normalize(request.SportType),
            BasePricePerHour = request.BasePricePerHour,
            Status = CourtStatus.Active
        };

        await _courtRepository.AddCourtAsync(court, cancellationToken);
        await _courtRepository.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(court.Id, BuildManageAccess(currentUserId, currentUserRole), cancellationToken);
    }

    public async Task<CourtDetailResponse> UpdateAsync(
        int id,
        UpdateCourtRequest request,
        Guid currentUserId,
        string currentUserRole,
        CancellationToken cancellationToken = default)
    {
        await ValidationHelper.ValidateAndThrowAsync(_updateValidator, request, cancellationToken);

        var court = await _courtRepository.GetByIdWithBranchForUpdateAsync(id, cancellationToken)
            ?? throw new NotFoundException("Sân", id);

        EnsureOwnership(court.Branch.ManagerId, currentUserId, currentUserRole);

        if (!court.Branch.IsActive)
        {
            throw new BadRequestException(
                "Không thể cập nhật sân thuộc chi nhánh đã ngừng hoạt động.",
                errorCode: "BRANCH_INACTIVE");
        }

        var courtName = request.Name.Trim();
        if (await _courtRepository.NameExistsInBranchAsync(court.BranchId, courtName, court.Id, cancellationToken))
        {
            throw new ConflictException(
                $"Tên sân '{courtName}' đã tồn tại trong chi nhánh này.",
                "COURT_NAME_ALREADY_EXISTS");
        }

        var clientRowVersion = Convert.FromBase64String(request.RowVersion.Trim());
        _courtRepository.SetOriginalRowVersion(court, clientRowVersion);

        court.Name = courtName;
        court.SportType = SportTypes.Normalize(request.SportType);
        court.BasePricePerHour = request.BasePricePerHour;
        court.Status = request.Status;

        await _courtRepository.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(court.Id, BuildManageAccess(currentUserId, currentUserRole), cancellationToken);
    }

    public async Task DeleteAsync(
        int id,
        Guid currentUserId,
        string currentUserRole,
        CancellationToken cancellationToken = default)
    {
        var court = await _courtRepository.GetByIdWithBranchForUpdateAsync(id, cancellationToken)
            ?? throw new NotFoundException("Sân", id);

        EnsureOwnership(court.Branch.ManagerId, currentUserId, currentUserRole);

        // Soft Delete (Inactive) thay vì xóa cứng để bảo toàn lịch sử đặt sân (FK ON DELETE RESTRICT).
        if (court.Status == CourtStatus.Inactive)
        {
            return;
        }

        court.Status = CourtStatus.Inactive;
        await _courtRepository.SaveChangesAsync(cancellationToken);
    }

    private static ReadAccessContext BuildManageAccess(Guid currentUserId, string currentUserRole) =>
        string.Equals(currentUserRole, AdminRole, StringComparison.OrdinalIgnoreCase)
            ? ReadAccessContext.Admin
            : new ReadAccessContext(IsAdmin: false, ManagerId: currentUserId);

    private static void EnsureOwnership(Guid? branchManagerId, Guid currentUserId, string currentUserRole)
    {
        // Chống IDOR: Manager chỉ được thao tác trên sân thuộc chi nhánh có ManagerId == currentUserId.
        if (!string.Equals(currentUserRole, AdminRole, StringComparison.OrdinalIgnoreCase) &&
            branchManagerId != currentUserId)
        {
            throw new ForbiddenException("Bạn chỉ có quyền quản lý sân thuộc chi nhánh do mình phụ trách.");
        }
    }
}
