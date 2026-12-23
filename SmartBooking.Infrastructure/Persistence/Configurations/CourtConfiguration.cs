using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartBooking.Domain.Entities;
using SmartBooking.Domain.Enums;

namespace SmartBooking.Infrastructure.Persistence.Configurations;

public class CourtConfiguration : IEntityTypeConfiguration<Court>
{
    public void Configure(EntityTypeBuilder<Court> builder)
    {
        builder.ToTable("Courts", t =>
        {
            t.HasCheckConstraint("CK_Courts_Price", "[BasePricePerHour] > 0");
            t.HasCheckConstraint("CK_Courts_Status", "[Status] IN ('Active', 'Maintenance', 'Inactive')");
        });

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(c => c.SportType)
            .IsRequired()
            .HasMaxLength(50);

        // Luôn chỉ định HasPrecision(18, 2) cho tiền tệ để tránh EF Core cảnh báo truncate trên SQL Server.
        builder.Property(c => c.BasePricePerHour)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.Property(c => c.Status)
            .IsRequired()
            .HasMaxLength(20)
            .HasConversion<string>()
            .HasDefaultValue(CourtStatus.Active);

        // IsRowVersion() đánh dấu cột ROWVERSION tự động tăng bởi SQL Server mỗi khi bản ghi được UPDATE
        // và EF Core tự thêm vào mệnh đề WHERE khi SaveChanges() (Optimistic Concurrency).
        builder.Property(c => c.RowVersion)
            .IsRowVersion();

        builder.Property(c => c.CreatedAt)
            .IsRequired()
            .HasColumnType("datetime2")
            .HasDefaultValueSql("SYSUTCDATETIME()");

        // Trong một chi nhánh không được trùng tên sân.
        builder.HasIndex(c => new { c.BranchId, c.Name })
            .HasDatabaseName("UQ_Courts_BranchId_Name")
            .IsUnique();

        builder.HasOne(c => c.Branch)
            .WithMany(b => b.Courts)
            .HasForeignKey(c => c.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
