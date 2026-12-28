using SilverMoon.Domain.Activity;
using SilverMoon.Domain.Common;

namespace SilverMoon.Domain.Funding;

/// <summary>Somebody whose money is in the project (a partner, a bank or a private lender) and the list of what came in and went back.</summary>
public class FundingSource : TrackedRecord
{
    public const int MaxNameLength = 120;
    public const int MaxNoteLength = 1000;

    private readonly List<FundingEntry> _entries = [];

    private FundingSource()
    {
    }

    public FundingSource(
        Guid id, Guid projectId, int position, string name, FundingKind kind, decimal? sharePercent, decimal? interestRate, string? note)
        : base(id, projectId)
    {
        Position = position;
        Edit(name, kind, sharePercent, interestRate, note);
    }

    public string Name { get; private set; } = null!;

    public FundingKind Kind { get; private set; }

    /// <summary>A partner's share of the profit, in percent.</summary>
    public decimal? SharePercent { get; private set; }

    /// <summary>Yearly interest, in percent.</summary>
    public decimal? InterestRate { get; private set; }

    public string? Note { get; private set; }

    public int Position { get; private set; }

    public IReadOnlyList<FundingEntry> Entries => _entries;

    public override RecordType RecordType => RecordType.FundingSource;

    public override string Title => Name;

    public void Edit(string name, FundingKind kind, decimal? sharePercent, decimal? interestRate, string? note)
    {
        Name = name.Trim();
        Kind = kind;
        SharePercent = sharePercent;
        InterestRate = interestRate;
        Note = Text.OrNull(note);
    }

    public void AddEntry(FundingEntry entry)
    {
        _entries.Add(entry);
    }

    /// <summary>The total of one type of entry in dollars, each at the rate of its day.</summary>
    public decimal Total(FundingEntryType type, UsdRates rates)
    {
        return _entries.Where(e => !e.IsDeleted && e.Type == type).Sum(e => Money.InUsd(e.Amount, e.Currency, rates.On(e.Date)));
    }
}
