using SilverMoon.Domain.Common;

namespace SilverMoon.Application.Contracts;

/// <summary>A total from the workbook next to the total of what is imported, and why they differ when they do.</summary>
public record ImportCheck
{
    public required ImportCheckKind Kind { get; init; }

    /// <summary>The workbook cell the total was read from.</summary>
    public required string Cell { get; init; }
    public required Currency Currency { get; init; }
    public required decimal Workbook { get; init; }
    public required decimal Imported { get; init; }

    /// <summary>What was added to or taken from the workbook's total; empty when the two are equal.</summary>
    public required IReadOnlyList<ImportDifference> Differences { get; init; }

    /// <summary>The workbook's total and the differences add up to what is imported.</summary>
    public required bool IsExplained { get; init; }
}
