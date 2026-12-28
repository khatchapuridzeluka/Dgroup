using SilverMoon.Domain.Common;

namespace SilverMoon.Application.Import;

/// <summary>One row copied from the workbook, read as an expense.</summary>
internal record PastedRow
{
    public required int Row { get; init; }
    public DateOnly? Date { get; init; }
    public required string Name { get; init; }
    public string? Supplier { get; init; }
    public required decimal Amount { get; init; }
    public required Currency Currency { get; init; }
    public required bool IsConstruction { get; init; }
    public string? Note { get; init; }
}
