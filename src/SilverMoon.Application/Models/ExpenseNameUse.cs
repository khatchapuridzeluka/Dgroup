using SilverMoon.Domain.Common;

namespace SilverMoon.Application.Models;

/// <summary>An expense name with how often it was used and the newest use's category, currency and kind.</summary>
public record ExpenseNameUse
{
    public required string Name { get; init; }
    public required int Count { get; init; }
    public required Guid CategoryId { get; init; }
    public required Currency Currency { get; init; }
    public required bool IsConstruction { get; init; }
}
