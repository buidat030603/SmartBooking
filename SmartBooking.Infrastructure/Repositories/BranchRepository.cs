using Microsoft.EntityFrameworkCore;
using SmartBooking.Application.Common.Models;
using SmartBooking.Application.DTOs.Branches;
using SmartBooking.Application.Interfaces;
using SmartBooking.Domain.Entities;
using SmartBooking.Domain.Enums;
using SmartBooking.Infrastructure.Persistence;

namespace SmartBooking.Infrastructure.Repositories;

public sealed class BranchRepository : IBranchRepository
{
    private readonly AppDbContext _context;

    public BranchRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<BranchResponse>> GetAllAsync(
        string? district,
        bool includeInactive,
        ReadAccessContext access,
        CancellationToken cancellationToken = default)
    {
        // Dùng AsNoTracking() + Select projection để SQL Server chỉ trả đúng cột cần thiết và COUNT(Courts) trong 1 query,
        // không tải toàn bộ danh sách Court lên RAM (tránh N+1 và thừa bộ nhớ).
        var query = _context.Branches.AsNoTracking();
        var isAdmin = access.IsAdmin;
        var hasManagerId = access.ManagerId.HasValue;
        var managerId = access.ManagerId;

        if (!includeInactive)
        {
            query = query.Where(b => b.IsActive);
        }
        else if (!isAdmin)
        {
            // Chống IDOR đọc: Manager chỉ xem thêm chi nhánh đã ngừng hoạt động do chính mình quản lý.
            query = hasManagerId
                ? query.Where(b => b.IsActive || b.ManagerId == managerId)
                : query.Where(b => b.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(district))
        {
            query = query.Where(b => b.District.Contains(district));
        }

        return await query
            .OrderBy(b => b.Name)
            .Select(b => new BranchResponse(
                b.Id,
                b.Name,
                b.Address,
                b.District,
                b.Phone,
                b.OpenTime,
                b.CloseTime,
                b.ManagerId,
                b.Manager != null ? b.Manager.FullName : null,
                b.IsActive,
                // Public/khách chỉ đếm sân Active để khớp với /api/courts; Admin/Manager chi nhánh đó đếm toàn bộ sân.
                b.Courts.Count(c => isAdmin || (hasManagerId && b.ManagerId == managerId) || c.Status == CourtStatus.Active),
                b.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<BranchResponse?> GetDetailByIdAsync(
        int id,
        ReadAccessContext access,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Branches
            .AsNoTracking()
            .Where(b => b.Id == id);

        var isAdmin = access.IsAdmin;
        var hasManagerId = access.ManagerId.HasValue;
        var managerId = access.ManagerId;

        // Ẩn chi nhánh đã ngừng hoạt động với khách vãng lai/Customer và Manager của chi nhánh khác.
        if (!isAdmin)
        {
            query = hasManagerId
                ? query.Where(b => b.IsActive || b.ManagerId == managerId)
                : query.Where(b => b.IsActive);
        }

        return await query
            .Select(b => new BranchResponse(
                b.Id,
                b.Name,
                b.Address,
                b.District,
                b.Phone,
                b.OpenTime,
                b.CloseTime,
                b.ManagerId,
                b.Manager != null ? b.Manager.FullName : null,
                b.IsActive,
                b.Courts.Count(c => isAdmin || (hasManagerId && b.ManagerId == managerId) || c.Status == CourtStatus.Active),
                b.CreatedAt))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> HasActivePricingRulesOutsideHoursAsync(
        int branchId,
        TimeOnly openTime,
        TimeOnly closeTime,
        CancellationToken cancellationToken = default)
    {
        // Kiểm tra xem có bảng giá đang hoạt động nào bị lọt ra ngoài giờ mở cửa mới của chi nhánh không.
        return await _context.PricingRules
            .AsNoTracking()
            .AnyAsync(
                p => p.IsActive &&
                     p.Court.BranchId == branchId &&
                     (p.StartTime < openTime || p.EndTime > closeTime),
                cancellationToken);
    }

    public async Task<Branch?> GetByIdAsNoTrackingAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.Branches
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
    }

    public async Task<Branch?> GetByIdForUpdateAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _context.Branches
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
    }

    public async Task AddAsync(Branch branch, CancellationToken cancellationToken = default)
    {
        await _context.Branches.AddAsync(branch, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}
