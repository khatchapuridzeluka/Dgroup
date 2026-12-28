using SilverMoon.Domain.Sales;

namespace SilverMoon.Application.Contracts;

public record DealResponse
{
    public required Guid Id { get; init; }
    public required Guid UnitId { get; init; }
    public required UnitType UnitType { get; init; }
    public required int UnitNumber { get; init; }
    public int? Floor { get; init; }
    public decimal? Area { get; init; }
    public required DealKind Kind { get; init; }
    public required string BuyerName { get; init; }
    public string? Phone { get; init; }
    public required decimal Price { get; init; }
    public decimal? PricePerM2 { get; init; }
    public required decimal Paid { get; init; }
    public required decimal Remaining { get; init; }
    public required int PaidPercent { get; init; }
    public required bool IsPaid { get; init; }
    public DateOnly? SignedOn { get; init; }
    public required bool IsMortgage { get; init; }
    public required bool IsRegistered { get; init; }
    public string? Note { get; init; }
    public required DealAccounting Accounting { get; init; }

    /// <summary>Oldest first; payments without a date keep the order they were entered in.</summary>
    public required IReadOnlyList<PaymentResponse> Payments { get; init; }
}
