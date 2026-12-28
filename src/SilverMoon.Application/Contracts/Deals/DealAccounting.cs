namespace SilverMoon.Application.Contracts;

public record DealAccounting
{
    /// <summary>Dollars that already went through the bank.</summary>
    public decimal? BankAmount { get; init; }

    /// <summary>Dollars still to come through the bank.</summary>
    public decimal? BankPlanned { get; init; }

    /// <summary>Lari for connecting gas, water and electricity.</summary>
    public decimal? UtilityFee { get; init; }
    public required bool IsUtilityFeePaid { get; init; }

    /// <summary>Lari the VAT is paid on.</summary>
    public decimal? VatPaid { get; init; }
    public string? VatPeriod { get; init; }

    /// <summary>Lari the VAT is not paid on yet.</summary>
    public decimal? VatPending { get; init; }
}
