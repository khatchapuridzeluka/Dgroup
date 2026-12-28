using System.Globalization;

namespace BuildMore.Infrastructure.Persistence;

/// <summary>A field's value as the history keeps it: plain text that does not depend on the server's language.</summary>
internal static class FieldText
{
    public static string? Of(object? value, IReadOnlyDictionary<Guid, string> names)
    {
        return value switch
        {
            null => null,
            bool flag => flag ? "true" : "false",
            decimal number => number.ToString("0.##", CultureInfo.InvariantCulture),
            DateOnly date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            DateTimeOffset moment => moment.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
            Guid id => names.GetValueOrDefault(id) ?? id.ToString(),
            _ => value.ToString(),
        };
    }
}
