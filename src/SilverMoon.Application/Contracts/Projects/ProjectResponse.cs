namespace SilverMoon.Application.Contracts;

public record ProjectResponse
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public string? Address { get; init; }
    public string? CadastralCode { get; init; }
    public string? Company { get; init; }
    public string? TaxId { get; init; }

    /// <summary>Lari per one dollar.</summary>
    public required decimal UsdRate { get; init; }
    public decimal? BankTarget { get; init; }
    public required DateTimeOffset UpdatedAt { get; init; }
}
