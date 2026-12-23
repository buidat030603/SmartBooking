using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartBooking.Domain.Entities;
using SmartBooking.Domain.Enums;

namespace SmartBooking.Infrastructure.Persistence.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("Bookings", t =>
        {
            t.HasCheckConstraint("CK_Bookings_Time", "[EndTime] > [StartTime]");
            t.HasCheckConstraint("CK_Bookings_TotalPrice", "[TotalPrice] >= 0");
        });

        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id)
            .HasDefaultValueSql("NEWID()");

        builder.Property(b => b.BookingDate)
            .IsRequired()
            .HasColumnType("date");

        builder.Property(b => b.StartTime)
            .IsRequired()
            .HasColumnType("time");

        builder.Property(b => b.EndTime)
            .IsRequired()
            .HasColumnType("time");

        builder.Property(b => b.TotalPrice)
            .IsRequired()
            .HasPrecision(18, 2);

        // Lưu enum dạng string NVARCHAR(20) để khớp schema SQL và dễ đọc khi debug/viết Stored Procedure.
        builder.Property(b => b.Status)
            .IsRequired()
            .HasMaxLength(20)
            .HasConversion<string>()
            .HasDefaultValue(BookingStatus.Pending);

        builder.Property(b => b.Notes)
            .HasMaxLength(500);

        builder.Property(b => b.CancelledReason)
            .HasMaxLength(255);

        builder.Property(b => b.CancelledAt)
            .HasColumnType("datetime2");

        builder.Property(b => b.CreatedAt)
            .IsRequired()
            .HasColumnType("datetime2")
            .HasDefaultValueSql("SYSUTCDATETIME()");

        builder.Property(b => b.UpdatedAt)
            .HasColumnType("datetime2");

        // Optimistic Concurrency token để chống ghi đè trạng thái khi có nhiều request đồng thời.
        builder.Property(b => b.RowVersion)
            .IsRowVersion();

        // Dùng Restrict thay vì Cascade để giữ lịch sử đặt sân và tránh lỗi multiple cascade paths trên SQL Server.
        builder.HasOne(b => b.User)
            .WithMany(u => u.Bookings)
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.Court)
            .WithMany(c => c.Bookings)
            .HasForeignKey(b => b.CourtId)
            .OnDelete(DeleteBehavior.Restrict);

        // Covering Index cho truy vấn kiểm tra trùng lịch / lấy Slot Grid:
        // Seek theo (CourtId, BookingDate, Status) và INCLUDE (StartTime, EndTime, TotalPrice, UserId) để tránh Key Lookup.
        builder.HasIndex(b => new { b.CourtId, b.BookingDate, b.Status })
            .HasDatabaseName("IX_Bookings_Court_Date_Status")
            .IncludeProperties(b => new { b.StartTime, b.EndTime, b.TotalPrice, b.UserId });

        // Covering Index phục vụ Hangfire job quét đơn Pending quá hạn 15 phút.
        builder.HasIndex(b => new { b.Status, b.CreatedAt })
            .HasDatabaseName("IX_Bookings_Pending_CreatedAt")
            .IncludeProperties(b => new { b.Id, b.CourtId, b.BookingDate, b.StartTime, b.EndTime });

        // Covering Index phục vụ API xem lịch sử đặt sân của người dùng.
        builder.HasIndex(b => new { b.UserId, b.CreatedAt })
            .HasDatabaseName("IX_Bookings_User_CreatedAt")
            .IncludeProperties(b => new { b.CourtId, b.BookingDate, b.StartTime, b.EndTime, b.TotalPrice, b.Status });
    }
}
