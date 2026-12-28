namespace SilverMoon.Application.Contracts;

public record RepriceResponse
{
    public required int Count { get; init; }
    public required decimal Area { get; init; }
    public required decimal ValueBefore { get; init; }
    public required decimal ValueAfter { get; init; }
}
