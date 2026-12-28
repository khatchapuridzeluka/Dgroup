using SilverMoon.Domain.Activity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SilverMoon.Infrastructure.Persistence.Configurations;

public class ActivityEntryConfiguration : IEntityTypeConfiguration<ActivityEntry>
{
    private const int UserNameLength = 80;
    private const int TitleLength = 400;

    public void Configure(EntityTypeBuilder<ActivityEntry> builder)
    {
        builder.ToTable("activity");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();
        builder.Property(a => a.By).HasMaxLength(UserNameLength);
        builder.Property(a => a.Action).IsName();
        builder.Property(a => a.RecordType).IsName();
        builder.Property(a => a.Title).HasMaxLength(TitleLength);
        builder.Property(a => a.Changes).IsJsonList();
        builder.HasIndex(a => new { a.ProjectId, a.At });
    }
}
