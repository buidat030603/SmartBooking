using Microsoft.EntityFrameworkCore;
using SmartBooking.Domain.Entities;
using SmartBooking.Domain.Enums;

namespace SmartBooking.Infrastructure.Persistence;

/// <summary>
/// Seed dữ liệu mẫu (môi trường Development) theo hướng idempotent:
/// chạy lại nhiều lần khi restart API vẫn không tạo bản ghi trùng lặp.
/// </summary>
public static class DbInitializer
{
    public static async Task SeedAsync(AppDbContext context, CancellationToken cancellationToken = default)
    {
        // 1. Đảm bảo 3 Roles mặc định tồn tại (khớp bảng Roles thực tế: Admin, Manager, Customer)
        if (!await context.Roles.AnyAsync(cancellationToken))
        {
            context.Roles.AddRange(
                new Role { Name = "Admin", Description = "Quản trị viên toàn hệ thống" },
                new Role { Name = "Manager", Description = "Chủ sân / Quản lý chi nhánh" },
                new Role { Name = "Customer", Description = "Khách hàng đặt sân" });

            await context.SaveChangesAsync(cancellationToken);
        }

        // 2. Seed Branches, Courts và PricingRules nếu bảng Branches đang trống.
        // Kiểm tra AnyAsync() giúp tránh lỗi vi phạm UQ_Courts_BranchId_Name khi restart ứng dụng.
        // Lưu ý: ManagerId để null (sẽ gán BranchManager khi có API Auth ở Task 6-10, tránh hardcode mật khẩu mẫu).
        if (await context.Branches.AnyAsync(cancellationToken))
        {
            return;
        }

        var branches = new List<Branch>
        {
            new()
            {
                Name = "SmartBooking Cầu Giấy",
                Address = "123 Trần Duy Hưng, Cầu Giấy, Hà Nội",
                District = "Cầu Giấy",
                Phone = "02431234561",
                OpenTime = new TimeOnly(6, 0),
                CloseTime = new TimeOnly(23, 0),
                Courts = new List<Court>
                {
                    CreateCourtWithRules("Sân Cầu Lông 1", "Badminton", 100_000m),
                    CreateCourtWithRules("Sân Cầu Lông 2", "Badminton", 100_000m),
                    CreateCourtWithRules("Sân Pickleball A", "Pickleball", 180_000m)
                }
            },
            new()
            {
                Name = "SmartBooking Đống Đa",
                Address = "45 Chùa Láng, Đống Đa, Hà Nội",
                District = "Đống Đa",
                Phone = "02431234562",
                OpenTime = new TimeOnly(6, 0),
                CloseTime = new TimeOnly(22, 30),
                Courts = new List<Court>
                {
                    CreateCourtWithRules("Sân Bóng Đá 5A", "Football", 350_000m),
                    CreateCourtWithRules("Sân Bóng Đá 5B", "Football", 350_000m),
                    CreateCourtWithRules("Sân Cầu Lông VIP", "Badminton", 120_000m)
                }
            },
            new()
            {
                Name = "SmartBooking Thanh Xuân",
                Address = "88 Nguyễn Trãi, Thanh Xuân, Hà Nội",
                District = "Thanh Xuân",
                Phone = "02431234563",
                OpenTime = new TimeOnly(5, 30),
                CloseTime = new TimeOnly(23, 0),
                Courts = new List<Court>
                {
                    CreateCourtWithRules("Sân Pickleball 1", "Pickleball", 160_000m),
                    CreateCourtWithRules("Sân Pickleball 2", "Pickleball", 160_000m),
                    CreateCourtWithRules("Sân Cầu Lông 3", "Badminton", 95_000m)
                }
            }
        };

        // EF Core tự insert Branches -> Courts -> PricingRules theo navigation properties
        // trong cùng một transaction khi gọi SaveChangesAsync().
        context.Branches.AddRange(branches);
        await context.SaveChangesAsync(cancellationToken);
    }

    private static Court CreateCourtWithRules(string name, string sportType, decimal basePricePerHour)
    {
        // Làm tròn về nghìn đồng để giá hiển thị đẹp trên API/UI.
        var morningPrice = Math.Round(basePricePerHour * 0.8m / 1000m) * 1000m;
        var peakPrice = Math.Round(basePricePerHour * 1.4m / 1000m) * 1000m;
        var weekendMorningPrice = Math.Round(basePricePerHour * 1.2m / 1000m) * 1000m;

        return new Court
        {
            Name = name,
            SportType = sportType,
            BasePricePerHour = basePricePerHour,
            Status = CourtStatus.Active,
            PricingRules = new List<PricingRule>
            {
                // Khung giờ sáng ưu đãi (áp dụng tất cả các ngày: DayOfWeek = null)
                new()
                {
                    DayOfWeek = null,
                    StartTime = new TimeOnly(6, 0),
                    EndTime = new TimeOnly(9, 0),
                    PricePerHour = morningPrice,
                    Label = "Giờ sáng ưu đãi",
                    IsActive = true
                },
                // Khung giờ vàng buổi tối (áp dụng tất cả các ngày: DayOfWeek = null)
                new()
                {
                    DayOfWeek = null,
                    StartTime = new TimeOnly(17, 0),
                    EndTime = new TimeOnly(21, 0),
                    PricePerHour = peakPrice,
                    Label = "Giờ vàng 17h-21h",
                    IsActive = true
                },
                // Phụ thu sáng cuối tuần (0 = Chủ nhật, 6 = Thứ bảy) để test ưu tiên DayOfWeek cụ thể ở Task 15
                new()
                {
                    DayOfWeek = 0,
                    StartTime = new TimeOnly(8, 0),
                    EndTime = new TimeOnly(12, 0),
                    PricePerHour = weekendMorningPrice,
                    Label = "Sáng Chủ nhật",
                    IsActive = true
                },
                new()
                {
                    DayOfWeek = 6,
                    StartTime = new TimeOnly(8, 0),
                    EndTime = new TimeOnly(12, 0),
                    PricePerHour = weekendMorningPrice,
                    Label = "Sáng Thứ bảy",
                    IsActive = true
                }
            }
        };
    }
}
