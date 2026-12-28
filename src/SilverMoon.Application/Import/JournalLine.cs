using SilverMoon.Domain.Common;

namespace SilverMoon.Application.Import;

/// <summary>One amount of the journal with its date and texts; a row with two amounts gives two lines, a row without any gives one with 0.</summary>
internal record JournalLine
{
    public required int Row { get; init; }
    public required DateOnly Date { get; init; }
    public required string Name { get; init; }
    public string? Detail { get; init; }
    public required decimal Amount { get; init; }
    public required Currency Currency { get; init; }
    public required bool IsConstruction { get; init; }
    public string? PaidBy { get; init; }

    /// <summary>What is written in the columns after the amounts.</summary>
    public string? Remark { get; init; }

    public string Text => Detail is null ? Name : $"{Name} {Detail}";
}
