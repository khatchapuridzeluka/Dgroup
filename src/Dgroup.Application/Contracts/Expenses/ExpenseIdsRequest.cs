namespace Dgroup.Application.Contracts;

public record ExpenseIdsRequest
{
    public required IReadOnlyList<Guid> Ids { get; init; }
}
