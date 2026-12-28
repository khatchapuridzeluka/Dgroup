using SilverMoon.Domain.Common;

namespace SilverMoon.Application.Contracts;

/// <summary>Something the import changed or could not settle, with the cell it is in, so a person can check it.</summary>
public record ImportNote
{
    public required ImportNoteKind Kind { get; init; }
    public string? Cell { get; init; }
    public string? Before { get; init; }
    public string? After { get; init; }
    public decimal? Amount { get; init; }
    public Currency? Currency { get; init; }

    /// <summary>How many rows it is about.</summary>
    public int Count { get; init; } = 1;
}
