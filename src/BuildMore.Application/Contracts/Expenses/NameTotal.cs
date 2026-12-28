namespace BuildMore.Application.Contracts;

public record NameTotal
{
    public required string Name { get; init; }
    public required MoneyTotal Total { get; init; }
}
