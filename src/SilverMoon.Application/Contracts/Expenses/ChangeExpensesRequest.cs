namespace SilverMoon.Application.Contracts;

/// <summary>Changes the given fields of several expenses at once; a field left out stays as it is.</summary>
public record ChangeExpensesRequest
{
    public required IReadOnlyList<Guid> Ids { get; init; }
    public DateOnly? Date { get; init; }
    public string? Name { get; init; }
    public string? Supplier { get; init; }
    public Guid? CategoryId { get; init; }
    public bool? IsConstruction { get; init; }
}
