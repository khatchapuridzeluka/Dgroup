using BuildMore.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuildMore.Infrastructure.Persistence.Configurations;

public class UnitPlanConfiguration : IEntityTypeConfiguration<UnitPlan>
{
    public void Configure(EntityTypeBuilder<UnitPlan> builder)
    {
        builder.ToTable("unit_plans");
        builder.HasKey(p => p.UnitId);
        builder.Property(p => p.OriginalType).HasMaxLength(40);
        builder.Property(p => p.PreviewType).HasMaxLength(40);
        builder.HasOne<Unit>().WithOne().HasForeignKey<UnitPlan>(p => p.UnitId).OnDelete(DeleteBehavior.Cascade);
    }
}
