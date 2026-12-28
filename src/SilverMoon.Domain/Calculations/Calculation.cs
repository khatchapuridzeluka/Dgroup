using SilverMoon.Domain.Activity;
using SilverMoon.Domain.Common;

namespace SilverMoon.Domain.Calculations;

/// <summary>A small list of amounts with a total, for the sums people used to work out on a spare sheet.</summary>
public class Calculation : TrackedRecord
{
    public const int MaxNameLength = 120;
    public const int MaxLineLength = 200;
    public const int MaxLines = 200;
    public const int MaxNoteLength = 1000;

    private Calculation()
    {
    }

    public Calculation(
        Guid id, Guid projectId, int position, string name, Currency currency, string? note, IReadOnlyList<CalculationLine> lines)
        : base(id, projectId)
    {
        Position = position;
        Edit(name, currency, note, lines);
    }

    public string Name { get; private set; } = null!;

    public Currency Currency { get; private set; }

    public string? Note { get; private set; }

    public int Position { get; private set; }

    public IReadOnlyList<CalculationLine> Lines { get; private set; } = [];

    public decimal Total => Lines.Sum(l => l.Amount);

    public override RecordType RecordType => RecordType.Calculation;

    public override string Title => $"{Name}, {Money.Text(Total, Currency)}";

    public void Edit(string name, Currency currency, string? note, IReadOnlyList<CalculationLine> lines)
    {
        Name = name.Trim();
        Currency = currency;
        Note = Text.OrNull(note);
        Lines = lines;
    }
}
