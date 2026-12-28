using SilverMoon.Application.Models;

namespace SilverMoon.Tests.Application.Import;

/// <summary>Builds a sheet cell by cell: <c>new SheetBuilder("ანგარიში").Set("C5", "ფანერა").Set("E5", 1500)</c>.</summary>
public class SheetBuilder(string name)
{
    private readonly Dictionary<(int Row, int Column), WorkbookCell> _cells = [];

    public SheetBuilder Set(string address, object value)
    {
        _cells[(int.Parse(address[1..]), address[0] - 'A' + 1)] = value switch
        {
            string text => new WorkbookCell { Text = text },
            DateOnly date => new WorkbookCell { Date = date },
            _ => new WorkbookCell { Number = Convert.ToDecimal(value) },
        };
        return this;
    }

    /// <summary>Fills a row from left to right; null leaves a cell empty.</summary>
    public SheetBuilder Row(int row, params object?[] values)
    {
        for (var i = 0; i < values.Length; i++)
        {
            if (values[i] is { } value)
            {
                Set($"{(char)('A' + i)}{row}", value);
            }
        }

        return this;
    }

    public WorkbookSheet Build()
    {
        return new WorkbookSheet(name, _cells);
    }
}
