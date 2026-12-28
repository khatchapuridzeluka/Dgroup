using BuildMore.Application.Contracts;

namespace BuildMore.Application.Import;

/// <summary>Everything read from the workbook, before any of it is saved.</summary>
public record ImportedWorkbook
{
    public required ImportedProject Project { get; init; }
    public required IReadOnlyList<ImportedUnit> Units { get; init; }
    public required IReadOnlyList<ImportedExpense> Expenses { get; init; }
    public required IReadOnlyList<ImportCheck> Checks { get; init; }
    public required IReadOnlyList<ImportNote> Notes { get; init; }
}
