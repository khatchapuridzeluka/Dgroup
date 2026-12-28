using SilverMoon.Domain.Common;

namespace SilverMoon.Application.Contracts;

/// <summary>Which expenses to look at; a filter left out does not narrow anything.</summary>
public record ExpenseQuery
{
    public const int DefaultPageSize = 50;

    /// <summary>Words looked for in the name, the supplier, who paid and the note; a number also finds that amount.</summary>
    public string? Search { get; init; }
    public Guid? CategoryId { get; init; }
    public string? Supplier { get; init; }
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
    public Currency? Currency { get; init; }

    /// <summary>True for construction expenses only, false for the others only.</summary>
    public bool? IsConstruction { get; init; }

    /// <summary>True for imported rows that had no amount.</summary>
    public bool? WithoutAmount { get; init; }
    public ExpenseSort Sort { get; init; } = ExpenseSort.Date;
    public bool Ascending { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = DefaultPageSize;
}
