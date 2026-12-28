using SilverMoon.Domain.Common;

namespace SilverMoon.Application.Import;

public record ImportedExpense
{
    public required DateOnly Date { get; init; }
    public required string Name { get; init; }
    public string? Supplier { get; init; }

    /// <summary>The key of one of the categories every project starts with.</summary>
    public required string Category { get; init; }
    public required decimal Amount { get; init; }
    public required Currency Currency { get; init; }
    public required bool IsConstruction { get; init; }
    public string? PaidBy { get; init; }
    public string? Note { get; init; }
    public required string Source { get; init; }
}
