using SilverMoon.Domain.Sales;

namespace SilverMoon.Application.Contracts;

public record DealRequest
{
    public required DealKind Kind { get; init; }
    public required string BuyerName { get; init; }
    public string? Phone { get; init; }

    /// <summary>In dollars. A sale needs one; a reservation or barter may have 0.</summary>
    public required decimal Price { get; init; }
    public DateOnly? SignedOn { get; init; }
    public required bool IsMortgage { get; init; }
    public required bool IsRegistered { get; init; }
    public string? Note { get; init; }

    /// <summary>A payment made at once, used only when the deal is added.</summary>
    public PaymentRequest? FirstPayment { get; init; }
}
