namespace SilverMoon.Application.Import;

/// <summary>A date cell of the journal: what was written, and the date it is read as.</summary>
internal record JournalDate
{
    public required int Row { get; init; }
    public required string Written { get; init; }
    public required DateOnly Date { get; init; }
    public required bool IsRepaired { get; init; }
}
