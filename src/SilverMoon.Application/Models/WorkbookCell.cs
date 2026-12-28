namespace SilverMoon.Application.Models;

/// <summary>A cell's value: a number, a text or a date. A formula counts as its last result, and an error as an empty cell.</summary>
public record WorkbookCell
{
    public decimal? Number { get; init; }
    public string? Text { get; init; }
    public DateOnly? Date { get; init; }
}
