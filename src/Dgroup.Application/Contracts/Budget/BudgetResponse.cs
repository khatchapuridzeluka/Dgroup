namespace Dgroup.Application.Contracts;

public record BudgetResponse
{
    public required IReadOnlyList<BudgetItemResponse> Items { get; init; }

    /// <summary>In dollars, like every total here.</summary>
    public required decimal Planned { get; init; }
    public required decimal Spent { get; init; }
    public required decimal Remaining { get; init; }
}
