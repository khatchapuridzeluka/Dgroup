namespace SilverMoon.Application.Import;

public record ImportedProject
{
    public string? Name { get; init; }
    public string? Address { get; init; }
    public string? CadastralCode { get; init; }
    public string? Company { get; init; }
    public string? TaxId { get; init; }
    public decimal? BankTarget { get; init; }
}
