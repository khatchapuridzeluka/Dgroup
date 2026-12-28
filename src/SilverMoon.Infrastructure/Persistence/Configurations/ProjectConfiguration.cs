using SilverMoon.Domain.Projects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SilverMoon.Infrastructure.Persistence.Configurations;

public class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ConfigureRecord("projects");
        builder.Property(p => p.Name).HasMaxLength(Project.MaxNameLength);
        builder.Property(p => p.Address).HasMaxLength(Project.MaxTextLength);
        builder.Property(p => p.CadastralCode).HasMaxLength(Project.MaxTextLength);
        builder.Property(p => p.Company).HasMaxLength(Project.MaxTextLength);
        builder.Property(p => p.TaxId).HasMaxLength(Project.MaxTextLength);
        builder.Property(p => p.UsdRate).HasPrecision(10, 4);
        builder.Property(p => p.BankTarget).IsMoney();
    }
}
