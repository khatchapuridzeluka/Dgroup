using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SilverMoon.Infrastructure.Persistence.Configurations;

/// <summary>Stores a list that is always read and written whole as one jsonb column.</summary>
internal static class JsonList
{
    public static void IsJsonList<TItem>(this PropertyBuilder<IReadOnlyList<TItem>> property)
    {
        property
            .HasColumnType("jsonb")
            .HasConversion(
                list => JsonSerializer.Serialize(list, JsonSerializerOptions.Web),
                json => JsonSerializer.Deserialize<List<TItem>>(json, JsonSerializerOptions.Web)!,
                new ValueComparer<IReadOnlyList<TItem>>(
                    (a, b) => a!.SequenceEqual(b!),
                    list => list.Aggregate(0, (hash, item) => HashCode.Combine(hash, item!.GetHashCode())),
                    list => list));
    }
}
