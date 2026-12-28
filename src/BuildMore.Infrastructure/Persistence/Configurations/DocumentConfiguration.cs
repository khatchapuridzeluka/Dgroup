using BuildMore.Domain.Documents;
using BuildMore.Domain.Projects;
using BuildMore.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuildMore.Infrastructure.Persistence.Configurations;

public class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.ConfigureRecord("documents");
        builder.Property(d => d.Name).HasMaxLength(Document.MaxNameLength);
        builder.Property(d => d.FileName).HasMaxLength(Document.MaxFileNameLength);
        builder.Property(d => d.ContentType).HasMaxLength(Document.MaxContentTypeLength);
        builder.HasOne<Project>().WithMany().HasForeignKey(d => d.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<DocumentGroup>().WithMany().HasForeignKey(d => d.GroupId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Unit>().WithMany().HasForeignKey(d => d.UnitId).OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(d => new { d.ProjectId, d.GroupId, d.IsDeleted });
        builder.HasIndex(d => d.UnitId);
    }
}
