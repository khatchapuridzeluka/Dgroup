using SilverMoon.Domain.Common;
using SilverMoon.Domain.Funding;

namespace SilverMoon.Application.Contracts;

public record FundingEntryRequest
{
    public required FundingEntryType Type { get; init; }

    /// <summary>Always above 0; the type says which way the money went.</summary>
    public required decimal Amount { get; init; }
    public required Currency Currency { get; init; }
    public DateOnly? Date { get; init; }
    public string? Note { get; init; }
}
