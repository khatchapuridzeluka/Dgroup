using System.Globalization;

namespace SilverMoon.Application.Models;

/// <summary>One sheet. Rows are counted from 1 and columns are letters, as Excel shows them.</summary>
public class WorkbookSheet
{
    private readonly IReadOnlyDictionary<(int Row, int Column), WorkbookCell> _cells;

    public WorkbookSheet(string name, IReadOnlyDictionary<(int Row, int Column), WorkbookCell> cells)
    {
        Name = name;
        _cells = cells;
        LastRow = cells.Count == 0 ? 0 : cells.Keys.Max(k => k.Row);
    }

    public string Name { get; }

    public int LastRow { get; }

    public decimal? Number(char column, int row)
    {
        return Cell(column, row)?.Number;
    }

    public DateOnly? Date(char column, int row)
    {
        return Cell(column, row)?.Date;
    }

    /// <summary>The cell's text with single spaces; null when the cell is empty or holds a number or a date.</summary>
    public string? Words(char column, int row)
    {
        var words = (Cell(column, row)?.Text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return words.Length == 0 ? null : string.Join(' ', words);
    }

    /// <summary>Like <see cref="Words"/>, but a number is read as text too: people type a quantity where the company goes.</summary>
    public string? Text(char column, int row)
    {
        return Words(column, row) ?? Cell(column, row)?.Number?.ToString("0.##", CultureInfo.InvariantCulture);
    }

    /// <summary>Where a cell is, as the import tells people: "ანგარიში!C78".</summary>
    public string Address(char column, int row)
    {
        return $"{Name}!{column}{row}";
    }

    private WorkbookCell? Cell(char column, int row)
    {
        return _cells.GetValueOrDefault((row, column - 'A' + 1));
    }
}
