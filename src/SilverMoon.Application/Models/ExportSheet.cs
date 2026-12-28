namespace SilverMoon.Application.Models;

public record ExportSheet
{
    public required string Name { get; init; }
    public required IReadOnlyList<ExportColumn> Columns { get; init; }

    /// <summary>One value per column: a text, a number, a date, or null for an empty cell.</summary>
    public required IReadOnlyList<IReadOnlyList<object?>> Rows { get; init; }
}
