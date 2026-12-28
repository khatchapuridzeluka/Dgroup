using System.Text.RegularExpressions;
using SilverMoon.Application.Contracts;
using SilverMoon.Application.Models;
using SilverMoon.Domain.Common;

namespace SilverMoon.Application.Import;

/// <summary>
/// Reads the expense journal: a date that counts until the next one, a name, a company, and the amount in one of four
/// columns (construction in lari and dollars, other in dollars and lari).
/// </summary>
internal static partial class JournalReader
{
    private const int ManyRows = 100;
    private const int PayerRows = 3;

    private static readonly (char Column, Currency Currency, bool IsConstruction)[] AmountColumns =
    [
        ('E', Currency.GEL, true),
        ('F', Currency.USD, true),
        ('G', Currency.USD, false),
        ('H', Currency.GEL, false),
    ];

    private static readonly char[] RemarkColumns = ['I', 'K', 'L'];

    private static readonly string[] Payers = ["თორნიკე", "საბა", "ეკა", "ცოტნე", "გელა", "დათუჩი"];

    public static Journal Read(WorkbookSheet sheet, int headerRow, List<ImportNote> notes)
    {
        var firstRow = Enumerable.Range(headerRow + 1, Math.Max(0, sheet.LastRow - headerRow))
            .FirstOrDefault(row => sheet.Text('C', row) is not null, sheet.LastRow + 1);
        var dates = JournalDates.Read(sheet, firstRow);
        notes.AddRange(DateNotes(sheet, dates, firstRow));

        var spelling = new Spelling();
        var lines = new List<JournalLine>();
        if (dates.Count > 0)
        {
            var date = dates[0].Date;
            var byRow = dates.ToDictionary(d => d.Row, d => d.Date);
            (char Column, Currency Currency, bool IsConstruction)? moved = null;
            for (var row = firstRow; row <= sheet.LastRow; row++)
            {
                date = byRow.GetValueOrDefault(row, date);
                if (sheet.Text('C', row) is not { } name)
                {
                    continue;
                }

                var line = new JournalLine
                {
                    Row = row,
                    Date = date,
                    Name = spelling.Fix(name, sheet.Address('C', row))!,
                    Detail = spelling.Fix(sheet.Text('D', row), sheet.Address('D', row)),
                    Amount = 0,
                    Currency = Currency.GEL,
                    IsConstruction = true,
                    Remark = Text.OrNull(string.Join(" · ", RemarkColumns.Select(c => sheet.Text(c, row)).OfType<string>())),
                };
                var amounts = Amounts(sheet, row);
                if (moved is { } fromAbove)
                {
                    lines.Add(WithAmount(line, sheet, fromAbove, row - 1));
                    moved = null;
                    continue;
                }

                if (amounts.Count == 2 && amounts[0].IsConstruction && !amounts[1].IsConstruction && IsWithoutAmount(sheet, row + 1))
                {
                    moved = amounts[1];
                    notes.Add(new ImportNote
                    {
                        Kind = ImportNoteKind.AmountMoved,
                        Cell = sheet.Address(amounts[1].Column, row),
                        Before = line.Text,
                        After = sheet.Text('C', row + 1),
                        Amount = sheet.Number(amounts[1].Column, row),
                        Currency = amounts[1].Currency,
                    });
                    amounts = [amounts[0]];
                }

                if (amounts.Count > 1)
                {
                    notes.Add(new ImportNote
                    {
                        Kind = ImportNoteKind.AmountSplit, Cell = sheet.Address('C', row), Before = line.Text, Count = amounts.Count,
                    });
                }

                lines.AddRange(amounts.Count == 0 ? [line] : amounts.Select(a => WithAmount(line, sheet, a, row)));
            }
        }

        notes.AddRange(spelling.Notes());
        return new Journal { Sheet = sheet, TotalsRow = firstRow - 1, Lines = WithPayers(lines) };
    }

    private static IEnumerable<ImportNote> DateNotes(WorkbookSheet sheet, IReadOnlyList<JournalDate> dates, int firstRow)
    {
        var named = Enumerable.Range(firstRow, Math.Max(0, sheet.LastRow - firstRow + 1)).Where(row => sheet.Text('C', row) is not null).ToList();
        if (dates.Count > 0 && named.Count(row => row < dates[0].Row) is > 0 and var undated)
        {
            yield return new ImportNote
            {
                Kind = ImportNoteKind.DateMissing,
                Cell = sheet.Address('A', firstRow),
                After = JournalDates.Text(dates[0].Date),
                Count = undated,
            };
        }

        for (var i = 0; i < dates.Count; i++)
        {
            var date = dates[i];
            if (date.IsRepaired)
            {
                yield return new ImportNote
                {
                    Kind = ImportNoteKind.DateRepaired,
                    Cell = sheet.Address('A', date.Row),
                    Before = date.Written,
                    After = JournalDates.Text(date.Date),
                };
            }

            var next = i + 1 < dates.Count ? dates[i + 1].Row : sheet.LastRow + 1;
            if (named.Count(row => row >= date.Row && row < next) is >= ManyRows and var repeated)
            {
                yield return new ImportNote
                {
                    Kind = ImportNoteKind.DateRepeated,
                    Cell = sheet.Address('A', date.Row),
                    Before = JournalDates.Text(date.Date),
                    Count = repeated,
                };
            }
        }
    }

    private static List<(char Column, Currency Currency, bool IsConstruction)> Amounts(WorkbookSheet sheet, int row)
    {
        return AmountColumns.Where(c => sheet.Number(c.Column, row) is not (null or 0)).ToList();
    }

    private static bool IsWithoutAmount(WorkbookSheet sheet, int row)
    {
        return sheet.Text('C', row) is not null && Amounts(sheet, row).Count == 0;
    }

    private static JournalLine WithAmount(
        JournalLine line, WorkbookSheet sheet, (char Column, Currency Currency, bool IsConstruction) from, int row)
    {
        return line with
        {
            Amount = Money.Round(sheet.Number(from.Column, row)!.Value),
            Currency = from.Currency,
            IsConstruction = from.IsConstruction,
        };
    }

    /// <summary>
    /// Reads who paid from remarks such as "485ლ თორნიკე". They are often written a row or a few too low, so the amount
    /// decides which of the last rows the remark is about; when it fits none, it stays only a remark.
    /// </summary>
    private static IReadOnlyList<JournalLine> WithPayers(List<JournalLine> lines)
    {
        for (var i = 0; i < lines.Count; i++)
        {
            if (Payer(lines[i].Remark) is not { } payer)
            {
                continue;
            }

            for (var j = i; j >= Math.Max(0, i - PayerRows); j--)
            {
                if (lines[j].PaidBy is null && lines[j].Amount == payer.Amount && lines[j].Currency == payer.Currency)
                {
                    lines[j] = lines[j] with { PaidBy = payer.Name };
                    break;
                }
            }
        }

        return lines;
    }

    private static (string Name, decimal Amount, Currency Currency)? Payer(string? remark)
    {
        var text = (remark ?? "").Replace("თ0რნიკე", "თორნიკე", StringComparison.Ordinal);
        var name = Payers.FirstOrDefault(p => text.Contains(p, StringComparison.Ordinal) && !text.Contains(p + "ს", StringComparison.Ordinal));
        var amounts = WholeNumber().Matches(text);
        return name is null || amounts.Count != 1
            ? null
            : (name, decimal.Parse(amounts[0].ValueSpan), text.Contains('$') ? Currency.USD : Currency.GEL);
    }

    [GeneratedRegex(@"\d+")]
    private static partial Regex WholeNumber();
}
