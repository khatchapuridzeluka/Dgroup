using SilverMoon.Domain.Funding;
using SilverMoon.Domain.Projects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SilverMoon.Infrastructure.Persistence.Configurations;

public class FundingEntryConfiguration : IEntityTypeConfiguration<FundingEntry>
{
    public void Configure(EntityTypeBuilder<FundingEntry> builder)
    {
        builder.ConfigureRecord("funding_entries");
        builder.Property(e => e.Type).IsName();
        builder.Property(e => e.Amount).IsMoney();
        builder.Property(e => e.Currency).IsName();
        builder.Property(e => e.Note).HasMaxLength(FundingEntry.MaxNoteLength);
        builder.Property(e => e.ImportedFrom).HasMaxLength(FundingEntry.MaxSourceLength);
        builder.HasOne<Project>().WithMany().HasForeignKey(e => e.ProjectId).OnDelete(DeleteBehavior.Restrict);
    }
}
