namespace SilverMoon.Domain.Expenses;

/// <summary>One of the categories a new project starts with. The key stays the same when people rename the category.</summary>
public record DefaultCategory
{
    public required string Key { get; init; }
    public required string Name { get; init; }
    public required string Color { get; init; }
    public CategoryKind Kind { get; init; } = CategoryKind.Cost;
}
