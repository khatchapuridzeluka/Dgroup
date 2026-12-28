namespace SilverMoon.Application.Import;

/// <summary>The expenses found in pasted text.</summary>
internal record PastedText
{
    public required IReadOnlyList<PastedRow> Rows { get; init; }

    /// <summary>Numbers of the rows that were left out because something is in them, but no name.</summary>
    public required IReadOnlyList<int> RowsWithoutName { get; init; }
}
