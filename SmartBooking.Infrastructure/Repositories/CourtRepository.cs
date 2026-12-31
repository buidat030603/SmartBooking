using Microsoft.EntityFrameworkCore;
using SmartBooking.Application.Common.Models;
using SmartBooking.Application.DTOs.Courts;
using SmartBooking.Application.Interfaces;
using SmartBooking.Domain.Entities;
using SmartBooking.Domain.Enums;
using SmartBooking.Infrastructure.Persistence;

namespace SmartBooking.Infrastructure.Repositories;

public sealed class CourtRepository : ICourtRepository
{
    private readonly AppDbContext _context;

    public CourtRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<CourtSummaryResponse>> GetPagedAsync(
        CourtQueryParameters query,
        ReadAccessContext access,
        CancellationToken cancellationToken = default)
    {
        // Giữ toàn bộ truy vấn dưới dạng IQueryable + AsNoTracking() để SQL Server xử lý lọc, đếm,
        // sắp xếp và phân trang (OFFSET/FETCH), tránh kéo toàn bộ bảng lên RAM (IEnumerable).
        IQueryable<Court> courtsQuery = _context.Courts.AsNoTracking();
        var isAdmin = access.IsAdmin;
        var hasManagerId = access.ManagerId.HasValue;
        var managerId = access.ManagerId;

        if (!isAdmin)
        {
            // Chống IDOR đọc: Manager chỉ xem thêm sân non-active thuộc chi nhánh do chính mình phụ trách;
            // khách vãng lai/Customer chỉ xem được sân Active thuộc chi nhánh đang hoạt động.
            courtsQuery = hasManagerId
                ? courtsQuery.Where(c => (c.Status == CourtStatus.Active && c.Branch.IsActive) || c.Branch.ManagerId == managerId)
                : courtsQuery.Where(c => c.Status == CourtStatus.Active && c.Branch.IsActive);
        }

        // Luôn áp dụng bộ lọc Status nếu client truyền (VD: Customer lọc ?status=Maintenance sẽ nhận danh sách rỗng thay vì bị bỏ qua).
        if (query.Status.HasValue)
        {
            courtsQuery = courtsQuery.Where(c => c.Status == query.Status.Value);
        }

        if (query.BranchId.HasValue)
        {
            courtsQuery = courtsQuery.Where(c => c.BranchId == query.BranchId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.District))
        {
            var district = query.District.Trim();
            courtsQuery = courtsQuery.Where(c => c.Branch.District.Contains(district));
        }

        if (!string.IsNullOrWhiteSpace(query.SportType))
        {
            var sportType = query.SportType.Trim();
            courtsQuery = courtsQuery.Where(c => c.SportType == sportType);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            courtsQuery = courtsQuery.Where(c =>
                c.Name.Contains(search) ||
                c.Branch.Name.Contains(search) ||
                c.SportType.Contains(search));
        }

        if (query.MinPrice.HasValue)
        {
            courtsQuery = courtsQuery.Where(c => c.BasePricePerHour >= query.MinPrice.Value);
        }

        if (query.MaxPrice.HasValue)
        {
            courtsQuery = courtsQuery.Where(c => c.BasePricePerHour <= query.MaxPrice.Value);
        }

        var totalCount = await courtsQuery.CountAsync(cancellationToken);
        if (totalCount == 0)
        {
            // Early return tránh chạy thêm 1 câu SQL OFFSET/FETCH thừa khi không có bản ghi nào khớp.
            return new PagedResult<CourtSummaryResponse>([], query.Page, query.PageSize, 0);
        }

        // Luôn kèm ThenBy(c => c.Id) để thứ tự phân trang ổn định (deterministic),
        // tránh lặp hoặc sót bản ghi giữa các trang khi nhiều sân có cùng giá hoặc cùng tên.
        var sortBy = query.SortBy?.Trim().ToLowerInvariant();
        courtsQuery = sortBy switch
        {
            "price_asc" => courtsQuery.OrderBy(c => c.BasePricePerHour).ThenBy(c => c.Id),
            "price_desc" => courtsQuery.OrderByDescending(c => c.BasePricePerHour).ThenBy(c => c.Id),
            "name_desc" => courtsQuery.OrderByDescending(c => c.Name).ThenBy(c => c.Id),
            "newest" => courtsQuery.OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id),
            _ => courtsQuery.OrderBy(c => c.Name).ThenBy(c => c.Id)
        };

        var rows = await courtsQuery
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(c => new
            {
                c.Id,
                c.BranchId,
                BranchName = c.Branch.Name,
                BranchDistrict = c.Branch.District,
                c.Name,
                c.SportType,
                c.BasePricePerHour,
                c.Status,
                ActivePricingRuleCount = c.PricingRules.Count(p => p.IsActive),
                c.CreatedAt
            })
            .ToListAsync(cancellationToken);

        // Map Status enum sang string sau khi đã phân trang (tối đa 50 dòng) để an toàn tuyệt đối với translation của EF Core.
        var items = rows
            .Select(r => new CourtSummaryResponse(
                r.Id,
                r.BranchId,
                r.BranchName,
                r.BranchDistrict,
                r.Name,
                r.SportType,
                r.BasePricePerHour,
                r.Status.ToString(),
                r.ActivePricingRuleCount,
                r.CreatedAt))
            .ToList();

        return new PagedResult<CourtSummaryResponse>(items, query.Page, query.PageSize, totalCount);
    }

    public async Task<CourtDetailResponse?> GetDetailByIdAsync(
        int id,
        ReadAccessContext access,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Court> courtQuery = _context.Courts
            .AsNoTracking()
            .Where(c => c.Id == id);

        var isAdmin = access.IsAdmin;
        var hasManagerId = access.ManagerId.HasValue;
        var managerId = access.ManagerId;

        if (!isAdmin)
        {
            courtQuery = hasManagerId
                ? courtQuery.Where(c => (c.Status == CourtStatus.Active && c.Branch.IsActive) || c.Branch.ManagerId == managerId)
                : courtQuery.Where(c => c.Status == CourtStatus.Active && c.Branch.IsActive);
        }

        var row = await courtQuery
            .Select(c => new
            {
                c.Id,
                c.BranchId,
                BranchName = c.Branch.Name,
                BranchAddress = c.Branch.Address,
                BranchDistrict = c.Branch.District,
                BranchOpenTime = c.Branch.OpenTime,
                BranchCloseTime = c.Branch.CloseTime,
                c.Name,
                c.SportType,
                c.BasePricePerHour,
                c.Status,
                c.RowVersion,
                c.CreatedAt,
                // Chỉ Admin hoặc đúng Manager chi nhánh đó mới thấy được bảng giá đang tắt (IsActive = false).
                PricingRules = c.PricingRules
                    .Where(p => isAdmin || (hasManagerId && c.Branch.ManagerId == managerId) || p.IsActive)
                    .OrderBy(p => p.DayOfWeek)
                    .ThenBy(p => p.StartTime)
                    .Select(p => new PricingRuleResponse(
                        p.Id,
                        p.CourtId,
                        p.DayOfWeek,
                        p.StartTime,
                        p.EndTime,
                        p.PricePerHour,
                        p.Label,
                        p.IsActive))
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return null;
        }

        return new CourtDetailResponse(
            row.Id,
            row.BranchId,
            row.BranchName,
            row.BranchAddress,
            row.BranchDistrict,
            row.BranchOpenTime,
            row.BranchCloseTime,
            row.Name,
            row.SportType,
            row.BasePricePerHour,
            row.Status.ToString(),
            Convert.ToBase64String(row.RowVersion),
            row.CreatedAt,
            row.PricingRules);
    }

    public async Task<bool> NameExistsInBranchAsync(
        int branchId,
        string courtName,
        int? excludeCourtId = null,
        CancellationToken cancellationToken = default)
    {
        return await _context.Courts
            .AsNoTracking()
            .AnyAsync(
                c => c.BranchId == branchId &&
                     c.Name == courtName &&
                     (!excludeCourtId.HasValue || c.Id != excludeCourtId.Value),
                cancellationToken);
    }

    public async Task<Court?> GetByIdWithBranchAsNoTrackingAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Courts
            .AsNoTracking()
            .Include(c => c.Branch)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<Court?> GetByIdWithBranchForUpdateAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Courts
            .Include(c => c.Branch)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public void SetOriginalRowVersion(Court court, byte[] rowVersion)
    {
        // Gán OriginalValue theo RowVersion client gửi lên để EF Core đưa vào mệnh đề WHERE RowVersion = @clientVersion
        // khi UPDATE -> phát hiện Lost Update và ném DbUpdateConcurrencyException (HTTP 409).
        _context.Entry(court).Property(c => c.RowVersion).OriginalValue = rowVersion;
    }

    public async Task AddCourtAsync(Court court, CancellationToken cancellationToken = default)
    {
        await _context.Courts.AddAsync(court, cancellationToken);
    }

    public async Task<IReadOnlyList<PricingRuleResponse>> GetPricingRulesByCourtIdAsync(
        int courtId,
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        return await _context.PricingRules
            .AsNoTracking()
            .Where(p => p.CourtId == courtId && (includeInactive || p.IsActive))
            .OrderBy(p => p.DayOfWeek)
            .ThenBy(p => p.StartTime)
            .Select(p => new PricingRuleResponse(
                p.Id,
                p.CourtId,
                p.DayOfWeek,
                p.StartTime,
                p.EndTime,
                p.PricePerHour,
                p.Label,
                p.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<PricingRule?> GetPricingRuleWithCourtAndBranchForUpdateAsync(
        int courtId,
        int ruleId,
        CancellationToken cancellationToken = default)
    {
        // Lọc theo cả ruleId và courtId để ngăn client dùng ruleId của sân khác qua URL của sân mình.
        return await _context.PricingRules
            .Include(p => p.Court)
            .ThenInclude(c => c.Branch)
            .FirstOrDefaultAsync(p => p.Id == ruleId && p.CourtId == courtId, cancellationToken);
    }

    public async Task<bool> HasOverlappingPricingRuleAsync(
        int courtId,
        int? dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        int? excludeRuleId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.PricingRules
            .AsNoTracking()
            .Where(p => p.CourtId == courtId && p.IsActive);

        // Tách rõ HasValue vs null để SQL Server sinh [DayOfWeek] = @p hoặc [DayOfWeek] IS NULL (tận dụng Index Seek trên IX_PricingRules_Court_Active).
        // Lưu ý: rule DayOfWeek cụ thể (VD: 0 = Chủ nhật) được phép giao giờ với rule chung (DayOfWeek = null)
        // vì thuật toán tính giá Task 15 sẽ ưu tiên rule theo thứ cụ thể trước.
        query = dayOfWeek.HasValue
            ? query.Where(p => p.DayOfWeek == dayOfWeek.Value)
            : query.Where(p => p.DayOfWeek == null);

        if (excludeRuleId.HasValue)
        {
            query = query.Where(p => p.Id != excludeRuleId.Value);
        }

        // Hai khoảng nửa mở [Start, End) chồng chéo khi và chỉ khi existing.Start < newEnd && existing.End > newStart.
        // VD: 06:00-09:00 và 09:00-12:00 chạm mốc 09:00 -> KHÔNG chồng chéo.
        return await query.AnyAsync(
            p => p.StartTime < endTime && p.EndTime > startTime,
            cancellationToken);
    }

    public async Task<T> ExecuteWithCourtLockAsync<T>(
        int courtId,
        Func<CancellationToken, Task<T>> action,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        // Khóa độc quyền mức dòng (UPDLOCK, HOLDLOCK) trên sân cha trong bảng Courts
        // để tuần tự hóa thao tác thêm/sửa PricingRules trên cùng 1 sân, chống Race Condition chồng chéo khung giờ
        // mà không khóa toàn bảng và tránh deadlock của Serializable range-lock.
        await _context.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM Courts WITH (UPDLOCK, HOLDLOCK) WHERE Id = {courtId}",
            cancellationToken);

        var result = await action(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task AddPricingRuleAsync(PricingRule rule, CancellationToken cancellationToken = default)
    {
        await _context.PricingRules.AddAsync(rule, cancellationToken);
    }

    public void RemovePricingRule(PricingRule rule)
    {
        _context.PricingRules.Remove(rule);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}
