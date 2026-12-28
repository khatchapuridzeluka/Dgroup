using SilverMoon.Domain.Common;
using SilverMoon.Domain.Funding;

namespace SilverMoon.Application.Contracts;

public record FundingEntryResponse
{
    public required Guid Id { get; init; }
    public required FundingEntryType Type { get; init; }
    public required decimal Amount { get; init; }
    public required Currency Currency { get; init; }
    public DateOnly? Date { get; init; }
    public string? Note { get; init; }
    public string? ImportedFrom { get; init; }
}
