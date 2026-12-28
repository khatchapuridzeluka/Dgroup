using SilverMoon.Domain.Common;

namespace SilverMoon.Application.Contracts;

/// <summary>An expense name with the category, currency and kind it was last saved with.</summary>
public record ExpenseNameSuggestion
{
    public required string Name { get; init; }
    public required int Count { get; init; }
    public required Guid CategoryId { get; init; }
    public required Currency Currency { get; init; }
    public required bool IsConstruction { get; init; }
}
