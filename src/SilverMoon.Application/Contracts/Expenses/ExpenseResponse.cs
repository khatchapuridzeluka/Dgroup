using SilverMoon.Domain.Common;

namespace SilverMoon.Application.Contracts;

public record ExpenseResponse
{
    public required Guid Id { get; init; }
    public required DateOnly Date { get; init; }
    public required string Name { get; init; }
    public string? Supplier { get; init; }
    public required Guid CategoryId { get; init; }
    public required decimal Amount { get; init; }
    public required Currency Currency { get; init; }
    public required bool IsConstruction { get; init; }
    public PaymentMethod? Method { get; init; }
    public string? PaidBy { get; init; }
    public string? Note { get; init; }

    /// <summary>The workbook row it was imported from.</summary>
    public string? Source { get; init; }
    public required DateTimeOffset UpdatedAt { get; init; }
    public required string UpdatedBy { get; init; }
}
