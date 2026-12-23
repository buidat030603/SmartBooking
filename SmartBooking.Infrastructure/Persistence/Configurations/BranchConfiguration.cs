using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartBooking.Domain.Entities;

namespace SmartBooking.Infrastructure.Persistence.Configurations;

public class BranchConfiguration : IEntityTypeConfiguration<Branch>
{
    public void Configure(EntityTypeBuilder<Branch> builder)
    {
        builder.ToTable("Branches", t =>
        {
            t.HasCheckConstraint("CK_Branches_Hours", "[CloseTime] > [OpenTime]");
        });

        builder.HasKey(b => b.Id);

        builder.Property(b => b.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(b => b.Address)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(b => b.District)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(b => b.Phone)
            .HasMaxLength(20);

        builder.Property(b => b.OpenTime)
            .IsRequired()
            .HasColumnType("time");

        builder.Property(b => b.CloseTime)
            .IsRequired()
            .HasColumnType("time");

        builder.Property(b => b.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(b => b.CreatedAt)
            .IsRequired()
            .HasColumnType("datetime2")
            .HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne(b => b.Manager)
            .WithMany(u => u.ManagedBranches)
            .HasForeignKey(b => b.ManagerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
