namespace SilverMoon.Application.Contracts;

public record ProjectRequest
{
    public required string Name { get; init; }
    public string? Address { get; init; }
    public string? CadastralCode { get; init; }
    public string? Company { get; init; }
    public string? TaxId { get; init; }

    /// <summary>Lari per one dollar.</summary>
    public required decimal UsdRate { get; init; }

    /// <summary>The amount in dollars the sales have to bring to the bank.</summary>
    public decimal? BankTarget { get; init; }
}
