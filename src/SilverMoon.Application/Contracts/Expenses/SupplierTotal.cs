namespace SilverMoon.Application.Contracts;

public record SupplierTotal
{
    public required string Supplier { get; init; }
    public required MoneyTotal Total { get; init; }
}
