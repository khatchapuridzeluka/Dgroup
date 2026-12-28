using SilverMoon.Domain.Sales;

namespace SilverMoon.Application.Import;

public record ImportedDeal
{
    public required DealKind Kind { get; init; }
    public required string BuyerName { get; init; }

    /// <summary>Every name the workbook uses for this buyer, for finding the payments in the journal.</summary>
    public required IReadOnlyList<string> Names { get; init; }
    public string? Phone { get; init; }
    public decimal Price { get; init; }
    public bool IsMortgage { get; init; }
    public bool IsRegistered { get; init; }
    public string? Note { get; init; }
    public decimal? BankAmount { get; init; }
    public decimal? BankPlanned { get; init; }
    public decimal? UtilityFee { get; init; }
    public bool IsUtilityFeePaid { get; init; }
    public decimal? VatPaid { get; init; }
    public string? VatPeriod { get; init; }
    public decimal? VatPending { get; init; }
    public IReadOnlyList<ImportedPayment> Payments { get; init; } = [];

    public decimal Paid => Payments.Sum(p => p.Amount);
}
