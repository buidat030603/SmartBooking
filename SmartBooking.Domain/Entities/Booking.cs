using SmartBooking.Domain.Enums;

namespace SmartBooking.Domain.Entities;

public class Booking
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public int CourtId { get; set; }
    public DateOnly BookingDate { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public decimal TotalPrice { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Pending;
    public string? Notes { get; set; }
    public string? CancelledReason { get; set; }
    public DateTime? CancelledAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Optimistic Concurrency token (SQL Server ROWVERSION):
    // Đảm bảo nếu 2 giao dịch cùng sửa trạng thái/thanh toán một đơn đặt sân, giao dịch sau sẽ nhận DbUpdateConcurrencyException.
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public User User { get; set; } = null!;
    public Court Court { get; set; } = null!;
    public Payment? Payment { get; set; }
}
