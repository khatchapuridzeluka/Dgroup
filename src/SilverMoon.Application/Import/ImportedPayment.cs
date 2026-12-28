namespace SilverMoon.Application.Import;

public record ImportedPayment
{
    public required decimal Amount { get; init; }
    public DateOnly? Date { get; init; }
    public string? Note { get; init; }

    /// <summary>The cell of the sales sheet, and the journal row the date came from.</summary>
    public required string Source { get; init; }
}
