namespace SilverMoon.Application.Contracts;

public record CategoryTotal
{
    public required Guid CategoryId { get; init; }
    public required MoneyTotal Total { get; init; }
}
