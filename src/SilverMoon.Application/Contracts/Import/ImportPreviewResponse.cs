namespace SilverMoon.Application.Contracts;

/// <summary>What an import of the workbook would bring in; nothing is saved yet.</summary>
public record ImportPreviewResponse
{
    /// <summary>The project's name and exchange rate, to confirm or change before the import.</summary>
    public required string Name { get; init; }
    public required decimal UsdRate { get; init; }
    public string? Address { get; init; }
    public string? CadastralCode { get; init; }
    public string? Company { get; init; }
    public required ImportCounts Counts { get; init; }
    public required MoneyTotal Expenses { get; init; }

    /// <summary>Sales in dollars: the agreed prices, what is paid and what is left.</summary>
    public required decimal Sales { get; init; }
    public required decimal Paid { get; init; }
    public required decimal Remaining { get; init; }
    public required IReadOnlyList<ImportCheck> Checks { get; init; }
    public required IReadOnlyList<ImportNote> Notes { get; init; }
}
