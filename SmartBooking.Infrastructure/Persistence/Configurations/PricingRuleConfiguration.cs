using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartBooking.Domain.Entities;

namespace SmartBooking.Infrastructure.Persistence.Configurations;

public class PricingRuleConfiguration : IEntityTypeConfiguration<PricingRule>
{
    public void Configure(EntityTypeBuilder<PricingRule> builder)
    {
        builder.ToTable("PricingRules", t =>
        {
            t.HasCheckConstraint("CK_PricingRules_Time", "[EndTime] > [StartTime]");
            t.HasCheckConstraint("CK_PricingRules_Price", "[PricePerHour] > 0");
            t.HasCheckConstraint("CK_PricingRules_DayOfWeek", "[DayOfWeek] IS NULL OR ([DayOfWeek] BETWEEN 0 AND 6)");
        });

        builder.HasKey(p => p.Id);

        builder.Property(p => p.DayOfWeek)
            .HasColumnType("int");

        builder.Property(p => p.StartTime)
            .IsRequired()
            .HasColumnType("time");

        builder.Property(p => p.EndTime)
            .IsRequired()
            .HasColumnType("time");

        builder.Property(p => p.PricePerHour)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.Property(p => p.Label)
            .HasMaxLength(100);

        builder.Property(p => p.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        // Xóa sân thì xóa luôn bảng giá gắn với sân đó (khớp ON DELETE CASCADE).
        builder.HasOne(p => p.Court)
            .WithMany(c => c.PricingRules)
            .HasForeignKey(p => p.CourtId)
            .OnDelete(DeleteBehavior.Cascade);

        // Covering Index giúp tra bảng giá động theo (CourtId, IsActive, DayOfWeek)
        // và lấy luôn StartTime, EndTime, PricePerHour ngay tại tầng Index, tránh Key Lookup.
        builder.HasIndex(p => new { p.CourtId, p.IsActive, p.DayOfWeek })
            .HasDatabaseName("IX_PricingRules_Court_Active")
            .IncludeProperties(p => new { p.StartTime, p.EndTime, p.PricePerHour, p.Label });
    }
}
