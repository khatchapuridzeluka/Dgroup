namespace SilverMoon.Application.Contracts;

/// <summary>What was typed before, most used first, so a new expense needs only a few letters.</summary>
public record ExpenseSuggestionsResponse
{
    public required IReadOnlyList<ExpenseNameSuggestion> Names { get; init; }
    public required IReadOnlyList<string> Suppliers { get; init; }
    public required IReadOnlyList<string> PaidBy { get; init; }
}
