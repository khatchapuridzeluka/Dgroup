namespace SilverMoon.Application.Import;

public record ImportedBudgetItem
{
    public required string Name { get; init; }

    /// <summary>In dollars.</summary>
    public required decimal Amount { get; init; }
    public string? Match { get; init; }
}
