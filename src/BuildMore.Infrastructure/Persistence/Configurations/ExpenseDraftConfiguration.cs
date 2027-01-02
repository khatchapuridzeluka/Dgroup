using System.Text.Json;
using System.Text.Json.Serialization;
using BuildMore.Domain.Chat;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuildMore.Infrastructure.Persistence.Configurations;

/// <summary>State and version are checked on every save, so two presses at the same moment cannot both count.</summary>
public class ExpenseDraftConfiguration : IEntityTypeConfiguration<ExpenseDraft>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public void Configure(EntityTypeBuilder<ExpenseDraft> builder)
    {
        builder.ToTable("expense_drafts");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).ValueGeneratedNever();
        builder.Property(d => d.State).IsName().IsConcurrencyToken();
        builder.Property(d => d.Version).IsConcurrencyToken();
        builder.Property(d => d.Values)
            .HasColumnType("jsonb")
            .HasConversion(
                values => JsonSerializer.Serialize(values, Json),
                json => JsonSerializer.Deserialize<ExpenseDraftValues>(json, Json)!);
        builder.HasOne<ChatConversation>().WithMany().HasForeignKey(d => d.ConversationId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(d => new { d.ConversationId, d.Number }).IsUnique();
    }
}
