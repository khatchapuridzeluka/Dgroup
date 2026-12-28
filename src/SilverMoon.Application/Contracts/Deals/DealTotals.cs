namespace SilverMoon.Application.Contracts;

public record DealTotals
{
    /// <summary>Sales only; reservations and barter are not money.</summary>
    public required int Sales { get; init; }
    public required int FullyPaid { get; init; }
    public required decimal Price { get; init; }
    public required decimal Paid { get; init; }
    public required decimal Remaining { get; init; }
    public required int PaidPercent { get; init; }
    public required int Payments { get; init; }
    public required int PaymentsWithoutDate { get; init; }

    /// <summary>Dollars of those payments; they count in what is paid but belong to no month.</summary>
    public required decimal PaidWithoutDate { get; init; }
    public required decimal BankAmount { get; init; }
    public required decimal BankPlanned { get; init; }

    /// <summary>What is missing to reach the project's bank target; null without a target.</summary>
    public decimal? BankMissing { get; init; }
    public required decimal UtilityPaid { get; init; }
    public required decimal UtilityDue { get; init; }
    public required decimal VatPaid { get; init; }
    public required decimal VatPending { get; init; }
}
