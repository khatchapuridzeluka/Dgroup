using SilverMoon.Domain.Chat;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SilverMoon.Infrastructure.Persistence.Configurations;

public class ModelCallConfiguration : IEntityTypeConfiguration<ModelCall>
{
    private const int ModelLength = 100;

    public void Configure(EntityTypeBuilder<ModelCall> builder)
    {
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.Model).HasMaxLength(ModelLength);
        builder.Property(c => c.Error).HasMaxLength(ModelCall.MaxErrorLength);
        builder.HasIndex(c => c.CreatedAt);
        builder.HasIndex(c => c.ConversationId);
    }
}
