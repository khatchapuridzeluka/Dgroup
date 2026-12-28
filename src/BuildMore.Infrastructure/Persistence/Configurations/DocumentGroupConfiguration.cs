using BuildMore.Domain.Documents;
using BuildMore.Domain.Projects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuildMore.Infrastructure.Persistence.Configurations;

public class DocumentGroupConfiguration : IEntityTypeConfiguration<DocumentGroup>
{
    public void Configure(EntityTypeBuilder<DocumentGroup> builder)
    {
        builder.ConfigureRecord("document_groups");
        builder.Property(g => g.Name).HasMaxLength(DocumentGroup.MaxNameLength);
        builder.HasOne<Project>().WithMany().HasForeignKey(g => g.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(g => new { g.ProjectId, g.IsDeleted, g.Position });
    }
}
