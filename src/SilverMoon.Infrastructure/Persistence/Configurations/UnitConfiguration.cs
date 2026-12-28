using SilverMoon.Domain.Projects;
using SilverMoon.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SilverMoon.Infrastructure.Persistence.Configurations;

public class UnitConfiguration : IEntityTypeConfiguration<Unit>
{
    public void Configure(EntityTypeBuilder<Unit> builder)
    {
        builder.ConfigureRecord("units");
        builder.Property(u => u.Type).IsName();
        builder.Property(u => u.Area).HasPrecision(10, 2);
        builder.Property(u => u.Price).IsMoney();
        builder.Property(u => u.Note).HasMaxLength(Unit.MaxNoteLength);
        builder.HasOne<Project>().WithMany().HasForeignKey(u => u.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(u => new { u.ProjectId, u.Type, u.Number }).IsUnique().HasFilter(TrackedRecordConfiguration.NotDeleted);
    }
}
