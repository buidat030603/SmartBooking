using SmartBooking.Domain.Enums;

namespace SmartBooking.Domain.Entities;

public class Court
{
    public int Id { get; set; }
    public int BranchId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string SportType { get; set; } = string.Empty;
    public decimal BasePricePerHour { get; set; }
    public CourtStatus Status { get; set; } = CourtStatus.Active;

    // Optimistic Concurrency token (SQL Server ROWVERSION):
    // Chặn hai request đặt/cập nhật cùng một sân ghi đè dữ liệu lên nhau mà không cần giữ lock lâu.
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Branch Branch { get; set; } = null!;
    public ICollection<PricingRule> PricingRules { get; set; } = new List<PricingRule>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
