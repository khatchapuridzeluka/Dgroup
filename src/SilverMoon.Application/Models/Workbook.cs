namespace SilverMoon.Application.Models;

public record Workbook
{
    public required IReadOnlyList<WorkbookSheet> Sheets { get; init; }
}
