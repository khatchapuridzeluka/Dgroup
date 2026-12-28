namespace SilverMoon.Application.Contracts;

public record DealAccountingRequest
{
    public decimal? BankAmount { get; init; }
    public decimal? BankPlanned { get; init; }
    public decimal? UtilityFee { get; init; }
    public required bool IsUtilityFeePaid { get; init; }
    public decimal? VatPaid { get; init; }
    public string? VatPeriod { get; init; }
    public decimal? VatPending { get; init; }
}
