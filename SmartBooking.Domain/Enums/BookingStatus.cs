namespace SmartBooking.Domain.Enums;

/// <summary>
/// Trạng thái vòng đời của một đơn đặt sân.
/// Lưu xuống DB dưới dạng chuỗi (VARCHAR(20)) thông qua HasConversion&lt;string&gt;() để dễ đọc trên SSMS và khớp CHECK constraint.
/// </summary>
public enum BookingStatus
{
    Pending,
    Confirmed,
    Cancelled,
    Completed
}
