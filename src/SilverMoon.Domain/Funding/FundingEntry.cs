using SilverMoon.Domain.Activity;
using SilverMoon.Domain.Common;

namespace SilverMoon.Domain.Funding;

public class FundingEntry : TrackedRecord
{
    public const int MaxNoteLength = 500;
    public const int MaxSourceLength = 80;

    private FundingEntry()
    {
    }

    public FundingEntry(
        Guid id, Guid projectId, Guid sourceId, FundingEntryType type, decimal amount, Currency currency, DateOnly? date, string? note,
        string? importedFrom = null)
        : base(id, projectId)
    {
        SourceId = sourceId;
        ImportedFrom = Text.OrNull(importedFrom);
        Edit(type, amount, currency, date, note);
    }

    public Guid SourceId { get; private set; }

    public FundingSource? Source { get; private set; }

    public FundingEntryType Type { get; private set; }

    public decimal Amount { get; private set; }

    public Currency Currency { get; private set; }

    public DateOnly? Date { get; private set; }

    public string? Note { get; private set; }

    /// <summary>The cell it was imported from, for example "Sheet3!C5"; null when somebody added it here.</summary>
    public string? ImportedFrom { get; private set; }

    public override RecordType RecordType => RecordType.FundingEntry;

    public override string Title => Source is null ? Money.Text(Amount, Currency) : $"{Source.Name}, {Money.Text(Amount, Currency)}";

    public void Edit(FundingEntryType type, decimal amount, Currency currency, DateOnly? date, string? note)
    {
        Type = type;
        Amount = amount;
        Currency = currency;
        Date = date;
        Note = Text.OrNull(note);
    }
}
