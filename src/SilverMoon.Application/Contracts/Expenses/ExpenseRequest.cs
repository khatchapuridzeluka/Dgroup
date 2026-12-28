using SilverMoon.Domain.Common;

namespace SilverMoon.Application.Contracts;

public record ExpenseRequest
{
    public required DateOnly Date { get; init; }
    public required string Name { get; init; }
    public string? Supplier { get; init; }

    /// <summary>Left out, a new expense gets the category its name had last, or one guessed from its words; a changed one keeps its own.</summary>
    public Guid? CategoryId { get; init; }

    /// <summary>Not 0; negative when the money came back.</summary>
    public required decimal Amount { get; init; }
    public required Currency Currency { get; init; }
    public required bool IsConstruction { get; init; }
    public PaymentMethod? Method { get; init; }
    public string? PaidBy { get; init; }
    public string? Note { get; init; }
}
