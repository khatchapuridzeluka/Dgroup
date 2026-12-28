using SilverMoon.Domain.Expenses;

namespace SilverMoon.Application.Contracts;

public record ExpenseCategoryRequest
{
    public required string Name { get; init; }
    public required string Color { get; init; }
    public required CategoryKind Kind { get; init; }
}
