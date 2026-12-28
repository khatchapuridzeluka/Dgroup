using SilverMoon.Domain.Budget;
using SilverMoon.Domain.Common;

namespace SilverMoon.Application.Contracts;

public record BudgetItemResponse
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required decimal Amount { get; init; }
    public required Currency Currency { get; init; }
    public required BudgetStatus Status { get; init; }
    public string? Match { get; init; }
    public string? Note { get; init; }

    /// <summary>What the matching expenses add up to, in the item's currency; null without search words.</summary>
    public decimal? Spent { get; init; }
    public int? SpentCount { get; init; }

    /// <summary>What is still to be spent, in the item's currency: 0 once it is done.</summary>
    public required decimal Remaining { get; init; }
}
