using SilverMoon.Application.Models;
using SilverMoon.Domain.Common;
using SilverMoon.Domain.Expenses;
using SilverMoon.Domain.Funding;

namespace SilverMoon.Application.Import;

/// <summary>
/// Reads the sheet about money from partners and the bank: one column each with what they put in (and, below 0, what they
/// got back), the interest paid to each, and the planned costs on the left. It has no dates; the interest that is also in
/// the journal gets its date from there.
/// </summary>
internal static class MoneyReader
{
    private const decimal InterestTolerance = 0.002m;

    private static readonly (char Money, char Interest, char? Remark, FundingKind Kind)[] Columns =
    [
        ('C', 'I', null, FundingKind.Partner),
        ('D', 'J', null, FundingKind.Partner),
        ('E', 'K', 'L', FundingKind.Bank),
    ];

    private static readonly Dictionary<string, (string Name, string? Match)> PlannedCosts = new()
    {
        ["პროკრედ"] = ("მიწა: პროკრედიტი", "პროკრედიტი"),
        ["მაია"] = ("მიწა: მაია", "მაია, ჩარიცხვა"),
        ["არქიტექტორი"] = ("არქიტექტორი", "არქიტექტორი"),
        ["კონსტრუქტორი"] = ("კონსტრუქტორი", "კონსტრუქტორი"),
        ["გეოლოგი"] = ("გეოლოგი", "გეოლოგი"),
        ["მერია"] = ("მერიის მოსაკრებელი", "მერიის მოსაკრებელი"),
        ["პროც.გელა"] = ("პროცენტი: გელა", null),
        ["პროც.დათ"] = ("პროცენტი: დათუჩი", null),
        ["პოც.ბანკი"] = ("პროცენტი: ბანკი", null),
        ["დღგ"] = ("დღგ", null),
        ["კრედ"] = ("კრედიტი", null),
    };

    public static IReadOnlyList<ImportedFundingSource> Funding(WorkbookSheet sheet, int headerRow, Journal? journal)
    {
        var first = FirstRow(headerRow);
        var interest = (journal?.Lines ?? [])
            .Where(l => l is { Currency: Currency.USD, Amount: > 0 } && CategoryGuess.For(l.Name, l.Detail) == DefaultCategories.Interest)
            .ToList();
        return Columns
            .Select(column => new ImportedFundingSource
            {
                Name = sheet.Words(column.Money, headerRow) ?? column.Kind.ToString(),
                Kind = column.Kind,
                Entries = Entries(sheet, column, first, interest, journal).ToList(),
            })
            .Where(source => source.Entries.Count > 0)
            .ToList();
    }

    public static IReadOnlyList<ImportedBudgetItem> Budget(WorkbookSheet sheet, int headerRow)
    {
        return Enumerable.Range(FirstRow(headerRow), Math.Max(0, sheet.LastRow - headerRow))
            .Select(row => (Name: sheet.Words('A', row), Amount: sheet.Number('B', row)))
            .Where(c => c.Name is not null && c.Amount is > 0)
            .Select(c =>
            {
                var known = PlannedCosts.GetValueOrDefault(c.Name!, (c.Name!, null));
                return new ImportedBudgetItem { Name = known.Name, Amount = Money.Round(c.Amount!.Value), Match = known.Match };
            })
            .ToList();
    }

    /// <summary>The titles take two rows and the sheet's own totals one.</summary>
    public static int FirstRow(int headerRow)
    {
        return headerRow + 3;
    }

    public static int TotalsRow(int headerRow)
    {
        return headerRow + 2;
    }

    /// <summary>The journal writes a partner's name beside the interest, and for the bank its name or nothing.</summary>
    private static bool IsPaidTo(JournalLine line, FundingKind kind)
    {
        return line.Name == "პროცენტი" && line.Detail is null or "კრედო" ? kind == FundingKind.Bank : kind != FundingKind.Bank;
    }

    private static IEnumerable<ImportedFundingEntry> Entries(
        WorkbookSheet sheet, (char Money, char Interest, char? Remark, FundingKind Kind) column, int firstRow, List<JournalLine> interest,
        Journal? journal)
    {
        for (var row = firstRow; row <= sheet.LastRow; row++)
        {
            if (sheet.Number(column.Money, row) is { } amount && amount != 0)
            {
                yield return new ImportedFundingEntry
                {
                    Type = amount > 0 ? FundingEntryType.Contribution : FundingEntryType.Return,
                    Amount = Money.Round(Math.Abs(amount)),
                    Source = sheet.Address(column.Money, row),
                };
            }
        }

        for (var row = firstRow; row <= sheet.LastRow; row++)
        {
            if (sheet.Number(column.Interest, row) is > 0 and var paid)
            {
                var line = interest.Find(l => Math.Abs(l.Amount - paid) <= paid * InterestTolerance && IsPaidTo(l, column.Kind));
                if (line is not null)
                {
                    interest.Remove(line);
                }

                var source = sheet.Address(column.Interest, row);
                yield return new ImportedFundingEntry
                {
                    Type = FundingEntryType.Interest,
                    Amount = Money.Round(paid),
                    Date = line?.Date,
                    Note = column.Remark is { } remark ? sheet.Words(remark, row) : null,
                    Source = line is null ? source : $"{source}, {journal!.Sheet.Address('C', line.Row)}",
                };
            }
        }
    }
}
