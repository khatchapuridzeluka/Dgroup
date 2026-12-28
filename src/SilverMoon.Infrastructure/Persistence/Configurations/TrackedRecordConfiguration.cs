using SilverMoon.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SilverMoon.Infrastructure.Persistence.Configurations;

/// <summary>What every tracked record's table has in common.</summary>
internal static class TrackedRecordConfiguration
{
    public const string NotDeleted = "NOT is_deleted";

    private const int UserNameLength = 80;

    public static void ConfigureRecord<TRecord>(this EntityTypeBuilder<TRecord> builder, string table)
        where TRecord : TrackedRecord
    {
        builder.ToTable(table);
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property(r => r.CreatedBy).HasMaxLength(UserNameLength);
        builder.Property(r => r.UpdatedBy).HasMaxLength(UserNameLength);
    }

    public static PropertyBuilder<decimal> IsMoney(this PropertyBuilder<decimal> property)
    {
        return property.HasPrecision(14, 2);
    }

    public static PropertyBuilder<decimal?> IsMoney(this PropertyBuilder<decimal?> property)
    {
        return property.HasPrecision(14, 2);
    }

    public static PropertyBuilder<TEnum> IsName<TEnum>(this PropertyBuilder<TEnum> property)
    {
        return property.HasConversion<string>().HasMaxLength(20);
    }
}
