namespace SilverMoon.Domain.Common;

public static class Text
{
    /// <summary>The text without spaces around it, or null when nothing is left.</summary>
    public static string? OrNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
