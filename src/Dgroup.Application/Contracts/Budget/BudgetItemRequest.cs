using Dgroup.Domain.Budget;
using Dgroup.Domain.Common;

namespace Dgroup.Application.Contracts;

public record BudgetItemRequest
{
    public required string Name { get; init; }
    public required decimal Amount { get; init; }
    public required Currency Currency { get; init; }
    public required BudgetStatus Status { get; init; }

    /// <summary>Words looked for in an expense's name and supplier, separated by commas; what matches counts as spent.</summary>
    public string? Match { get; init; }
    public string? Note { get; init; }
}
