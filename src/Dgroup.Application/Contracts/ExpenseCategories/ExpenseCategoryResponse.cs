using Dgroup.Domain.Expenses;

namespace Dgroup.Application.Contracts;

public record ExpenseCategoryResponse
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required string Color { get; init; }
    public required CategoryKind Kind { get; init; }
    public required int ExpenseCount { get; init; }
}
