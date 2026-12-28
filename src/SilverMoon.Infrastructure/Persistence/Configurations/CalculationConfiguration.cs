using SilverMoon.Domain.Calculations;
using SilverMoon.Domain.Projects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SilverMoon.Infrastructure.Persistence.Configurations;

public class CalculationConfiguration : IEntityTypeConfiguration<Calculation>
{
    public void Configure(EntityTypeBuilder<Calculation> builder)
    {
        builder.ConfigureRecord("calculations");
        builder.Property(c => c.Name).HasMaxLength(Calculation.MaxNameLength);
        builder.Property(c => c.Currency).IsName();
        builder.Property(c => c.Note).HasMaxLength(Calculation.MaxNoteLength);
        builder.Property(c => c.Lines).IsJsonList();
        builder.HasOne<Project>().WithMany().HasForeignKey(c => c.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(c => new { c.ProjectId, c.IsDeleted, c.Position });
    }
}
