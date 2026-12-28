namespace SilverMoon.Application.Import;

/// <summary>A unit in the shorter list: often with the buyer's full name, and with what is planned to go through the bank.</summary>
internal record RegisterRow
{
    public string? Buyer { get; init; }
    public decimal? Area { get; init; }
    public bool IsRegistered { get; init; }
    public bool IsMortgage { get; init; }
    public decimal? BankPlanned { get; init; }
}
