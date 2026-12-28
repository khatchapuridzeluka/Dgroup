using BuildMore.Domain.Common;

namespace BuildMore.Application.Contracts;

public record ExpenseRequest
{
    public required DateOnly Date { get; init; }
    public required string Name { get; init; }
    public string? Supplier { get; init; }

    /// <summary>Left out with CategoryName too, a new expense gets the category its name had last, or სხვა; a changed one keeps its own.</summary>
    public Guid? CategoryId { get; init; }

    /// <summary>A category by its name, as it was typed: the project's category of that name, or a new one made with it. Wins over CategoryId.</summary>
    public string? CategoryName { get; init; }

    /// <summary>Not 0; negative when the money came back.</summary>
    public required decimal Amount { get; init; }
    public required Currency Currency { get; init; }
    public required bool IsConstruction { get; init; }
    public PaymentMethod? Method { get; init; }
    public string? PaidBy { get; init; }
    public string? Note { get; init; }
}
