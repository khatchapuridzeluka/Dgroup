using SilverMoon.Domain.Chat;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SilverMoon.Infrastructure.Persistence.Configurations;

public class ChatMessageConfiguration : IEntityTypeConfiguration<ChatMessage>
{
    private const int UserNameLength = 80;

    public void Configure(EntityTypeBuilder<ChatMessage> builder)
    {
        builder.ToTable("chat_messages");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.Property(m => m.Role).IsName();
        builder.Property(m => m.By).HasMaxLength(UserNameLength);
        builder.Property(m => m.Tools).IsJsonList();
        builder.Property(m => m.Links).IsJsonList();
        builder.HasIndex(m => new { m.ConversationId, m.Sequence }).IsUnique();
    }
}
