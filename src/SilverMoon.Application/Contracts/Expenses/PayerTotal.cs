namespace SilverMoon.Application.Contracts;

public record PayerTotal
{
    public required string PaidBy { get; init; }

    public required MoneyTotal Total { get; init; }
}
