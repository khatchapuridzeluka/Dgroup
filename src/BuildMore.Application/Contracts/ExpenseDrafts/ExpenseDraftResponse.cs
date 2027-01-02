using BuildMore.Domain.Chat;
using BuildMore.Domain.Common;

namespace BuildMore.Application.Contracts;

/// <summary>An expense the assistant wrote down and that waits for its person's agreement; a field nobody gave is null.</summary>
public record ExpenseDraftResponse
{
    /// <summary>Also the expense's ID once it is saved.</summary>
    public required Guid Id { get; init; }

    /// <summary>Sent back with the agreement, so nobody agrees to a version they did not see.</summary>
    public required int Version { get; init; }
    public required ExpenseDraftState State { get; init; }
    public required string Name { get; init; }
    public required decimal Amount { get; init; }
    public required Currency Currency { get; init; }
    public required DateOnly Date { get; init; }

    /// <summary>The category it will get: the one that was said, or the one this name had last; null when it will be სხვა.</summary>
    public string? Category { get; init; }

    /// <summary>Whether saving adds the category to the list.</summary>
    public required bool IsNewCategory { get; init; }
    public string? Supplier { get; init; }
    public required bool IsConstruction { get; init; }
    public string? PaidBy { get; init; }
    public PaymentMethod? Method { get; init; }
    public string? Note { get; init; }
}
