using SilverMoon.Domain.Funding;
using SilverMoon.Domain.Projects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SilverMoon.Infrastructure.Persistence.Configurations;

public class FundingSourceConfiguration : IEntityTypeConfiguration<FundingSource>
{
    public void Configure(EntityTypeBuilder<FundingSource> builder)
    {
        builder.ConfigureRecord("funding_sources");
        builder.Property(s => s.Name).HasMaxLength(FundingSource.MaxNameLength);
        builder.Property(s => s.Kind).IsName();
        builder.Property(s => s.SharePercent).HasPrecision(5, 2);
        builder.Property(s => s.InterestRate).HasPrecision(5, 2);
        builder.Property(s => s.Note).HasMaxLength(FundingSource.MaxNoteLength);
        builder.HasOne<Project>().WithMany().HasForeignKey(s => s.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(s => s.Entries).WithOne(e => e.Source).HasForeignKey(e => e.SourceId).OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(s => s.Entries).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex(s => new { s.ProjectId, s.IsDeleted, s.Position });
    }
}
