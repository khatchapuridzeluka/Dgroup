using SilverMoon.Domain.Activity;
using SilverMoon.Domain.Common;

namespace SilverMoon.Domain.Budget;

/// <summary>A cost the project plans for. When it has search words, the expenses containing them count as spent on it.</summary>
public class BudgetItem : TrackedRecord
{
    public const int MaxNameLength = 120;
    public const int MaxMatchLength = 120;
    public const int MaxNoteLength = 1000;

    private BudgetItem()
    {
    }

    public BudgetItem(
        Guid id, Guid projectId, int position, string name, decimal amount, Currency currency, BudgetStatus status, string? match, string? note)
        : base(id, projectId)
    {
        Position = position;
        Edit(name, amount, currency, status, match, note);
    }

    public string Name { get; private set; } = null!;

    public decimal Amount { get; private set; }

    public Currency Currency { get; private set; }

    public BudgetStatus Status { get; private set; }

    /// <summary>Words looked for in an expense's name and supplier, separated by commas; null when nothing is counted.</summary>
    public string? Match { get; private set; }

    public string? Note { get; private set; }

    public int Position { get; private set; }

    public override RecordType RecordType => RecordType.BudgetItem;

    public override string Title => $"{Name}, {Money.Text(Amount, Currency)}";

    public void Edit(string name, decimal amount, Currency currency, BudgetStatus status, string? match, string? note)
    {
        Name = name.Trim();
        Amount = amount;
        Currency = currency;
        Status = status;
        Match = Text.OrNull(match);
        Note = Text.OrNull(note);
    }

    public IReadOnlyList<string> MatchWords()
    {
        return Match is null ? [] : Match.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
