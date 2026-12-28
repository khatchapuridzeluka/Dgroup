using System.Text;
using SilverMoon.Domain.Common;

namespace SilverMoon.Application.Import;

/// <summary>
/// Reads rows copied from the expense journal. People select different columns, so the first column with words is taken as
/// the name, and the others are found from there as they are in the journal: dates before it, then the company, then the
/// four amounts, then remarks.
/// </summary>
internal static class PastedRows
{
    private static readonly (Currency Currency, bool IsConstruction)[] Amounts =
        [(Currency.GEL, true), (Currency.USD, true), (Currency.USD, false), (Currency.GEL, false)];

    private static readonly string[] Titles = ["მასალის დასახელება", "დასახელება", "გასავალი"];

    public static PastedText Read(string text)
    {
        var rows = Cells(text);
        var nameColumn = NameColumn(rows);
        if (nameColumn < 0)
        {
            return new PastedText { Rows = [], RowsWithoutName = [] };
        }

        var width = rows.Max(r => r.Count);
        var hasSupplier = width - nameColumn > 2;
        var firstAmount = nameColumn + (hasSupplier ? 2 : 1);
        var spelling = new Spelling();
        var read = new List<PastedRow>();
        var withoutName = new List<int>();
        DateOnly? date = null;
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            date = row.Take(nameColumn).Select(Date).FirstOrDefault(d => d is not null) ?? date;
            var name = Cell(row, nameColumn);
            if (name is null && row.Any(c => c.Length > 0 && Date(c) is null))
            {
                withoutName.Add(i + 1);
            }

            if (name is null || Titles.Contains(name))
            {
                continue;
            }

            var line = new PastedRow
            {
                Row = i + 1,
                Date = date,
                Name = spelling.Fix(name, "")!,
                Supplier = hasSupplier ? spelling.Fix(Cell(row, nameColumn + 1), "") : null,
                Amount = 0,
                Currency = Currency.GEL,
                IsConstruction = true,
                Note = Domain.Common.Text.OrNull(string.Join(" · ", row.Skip(firstAmount + Amounts.Length).Where(c => c.Length > 0))),
            };
            var amounts = Amounts
                .Select((kind, position) => (Kind: kind, Amount: AmountText.Read(Cell(row, firstAmount + position))))
                .Where(a => a.Amount is not (null or 0))
                .ToList();
            read.AddRange(amounts.Count == 0
                ? [line]
                : amounts.Select(a => line with
                {
                    Amount = Money.Round(a.Amount!.Value), Currency = a.Kind.Currency, IsConstruction = a.Kind.IsConstruction,
                }));
        }

        return new PastedText { Rows = read, RowsWithoutName = withoutName };
    }

    private static int NameColumn(IReadOnlyList<IReadOnlyList<string>> rows)
    {
        var width = rows.Count == 0 ? 0 : rows.Max(r => r.Count);
        for (var column = 0; column < width; column++)
        {
            var filled = rows.Select(r => Cell(r, column)).OfType<string>().ToList();
            if (filled.Count > 0 && filled.Count(c => AmountText.Read(c) is null && Date(c) is null) * 2 > filled.Count)
            {
                return column;
            }
        }

        return -1;
    }

    private static string? Cell(IReadOnlyList<string> row, int column)
    {
        return column < row.Count && row[column].Length > 0 ? row[column] : null;
    }

    private static DateOnly? Date(string text)
    {
        return JournalDates.Parts(text) is { } parts && text.All(c => char.IsAsciiDigit(c) || ". ,/-'".Contains(c))
            ? JournalDates.Valid(parts.Year, parts.Month, parts.Day)
            : null;
    }

    /// <summary>Splits the copied text; Excel puts a cell in quotation marks when it has a line break inside.</summary>
    private static List<IReadOnlyList<string>> Cells(string text)
    {
        var rows = new List<IReadOnlyList<string>>();
        var row = new List<string>();
        var cell = new StringBuilder();
        var isQuoted = false;
        foreach (var letter in text.Replace("\r\n", "\n", StringComparison.Ordinal))
        {
            if (letter == '"' && (isQuoted || cell.Length == 0))
            {
                isQuoted = !isQuoted;
            }
            else if (letter is '\t' or '\n' && !isQuoted)
            {
                AddCell();
                if (letter == '\n')
                {
                    AddRow();
                }
            }
            else
            {
                cell.Append(letter);
            }
        }

        AddCell();
        AddRow();
        return rows;

        void AddCell()
        {
            row.Add(string.Join(' ', cell.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)));
            cell.Clear();
        }

        void AddRow()
        {
            rows.Add(row);
            row = [];
        }
    }
}
