using BuildMore.Domain.Chat;
using BuildMore.Domain.Projects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuildMore.Infrastructure.Persistence.Configurations;

public class ChatConversationConfiguration : IEntityTypeConfiguration<ChatConversation>
{
    public void Configure(EntityTypeBuilder<ChatConversation> builder)
    {
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.HasOne<Project>().WithMany().HasForeignKey(c => c.ProjectId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(c => c.Messages).WithOne().HasForeignKey(m => m.ConversationId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(c => c.WhatsAppNumber).HasColumnName("whatsapp_number").HasMaxLength(20);
        builder.HasIndex(c => new { c.ProjectId, c.LastActivityAt });
        builder.HasIndex(c => new { c.ProjectId, c.WhatsAppNumber, c.LastActivityAt });
    }
}
