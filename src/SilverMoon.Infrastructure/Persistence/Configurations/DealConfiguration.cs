using SilverMoon.Domain.Projects;
using SilverMoon.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SilverMoon.Infrastructure.Persistence.Configurations;

public class DealConfiguration : IEntityTypeConfiguration<Deal>
{
    public void Configure(EntityTypeBuilder<Deal> builder)
    {
        builder.ConfigureRecord("deals");
        builder.Property(d => d.Kind).IsName();
        builder.Property(d => d.BuyerName).HasMaxLength(Deal.MaxBuyerLength);
        builder.Property(d => d.Phone).HasMaxLength(Deal.MaxPhoneLength);
        builder.Property(d => d.Price).IsMoney();
        builder.Property(d => d.Note).HasMaxLength(Deal.MaxNoteLength);
        builder.Property(d => d.BankAmount).IsMoney();
        builder.Property(d => d.BankPlanned).IsMoney();
        builder.Property(d => d.UtilityFee).IsMoney();
        builder.Property(d => d.VatPaid).IsMoney();
        builder.Property(d => d.VatPeriod).HasMaxLength(Deal.MaxVatPeriodLength);
        builder.Property(d => d.VatPending).IsMoney();
        builder.HasOne<Project>().WithMany().HasForeignKey(d => d.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(d => d.Unit).WithMany().HasForeignKey(d => d.UnitId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(d => d.Payments).WithOne(p => p.Deal).HasForeignKey(p => p.DealId).OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(d => d.Payments).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex(d => d.UnitId).IsUnique().HasFilter(TrackedRecordConfiguration.NotDeleted);
        builder.HasIndex(d => new { d.ProjectId, d.IsDeleted });
    }
}
