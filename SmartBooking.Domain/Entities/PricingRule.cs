namespace SmartBooking.Domain.Entities;

public class PricingRule
{
    public int Id { get; set; }
    public int CourtId { get; set; }

    // 0 = Chủ nhật .. 6 = Thứ bảy; null = áp dụng tất cả các ngày. Khớp kiểu INT NULL trong SmartBookingDb.
    public int? DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public decimal PricePerHour { get; set; }
    public string? Label { get; set; }
    public bool IsActive { get; set; } = true;

    public Court Court { get; set; } = null!;
}
