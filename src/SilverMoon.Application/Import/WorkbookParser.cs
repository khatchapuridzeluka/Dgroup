using SilverMoon.Application.Contracts;
using SilverMoon.Application.Exceptions;
using SilverMoon.Application.Models;
using SilverMoon.Domain.Common;
using SilverMoon.Domain.Expenses;

namespace SilverMoon.Application.Import;

/// <summary>Turns the company's workbook into records. Nothing is saved here, so the same reading serves the preview and the import.</summary>
public static class WorkbookParser
{
    public static ImportedWorkbook Parse(Workbook workbook)
    {
        var notes = new List<ImportNote>();
        var register = SheetFinder.Register(workbook) is { } registerSheet ? RegisterReader.Read(registerSheet) : null;
        var sales = SheetFinder.Sales(workbook) is { } salesSheet ? SalesReader.Read(salesSheet, register, notes) : null;
        var journal = SheetFinder.Journal(workbook) is { } found ? JournalReader.Read(found.Sheet, found.HeaderRow, notes) : null;
        if (sales is null && journal is null)
        {
            throw new InvalidRequestException(
                ErrorCode.WorkbookUnknown, "The workbook has neither the expense journal nor the sales sheet this import knows.");
        }

        var matches = journal is null ? null : PaymentMatcher.Match(journal, sales?.Units ?? [], notes);
        var units = matches?.Units ?? sales?.Units ?? [];
        var expenses = journal is null ? [] : Expenses(journal, matches!);
        var money = SheetFinder.Money(workbook);
        var funding = money is null ? [] : MoneyReader.Funding(money.Value.Sheet, money.Value.HeaderRow, journal);
        var checks = new List<ImportCheck>();
        if (journal is not null)
        {
            checks.AddRange(ImportChecks.OfJournal(journal, expenses, matches!));
        }

        if (sales is not null)
        {
            checks.AddRange(ImportChecks.OfSales(sales, units));
        }

        if (money is not null)
        {
            checks.AddRange(ImportChecks.OfMoney(money.Value.Sheet, money.Value.HeaderRow, funding));
        }

        AddUndatedNote(units, notes);
        return new ImportedWorkbook
        {
            Project = sales?.Project ?? new ImportedProject(),
            Units = units,
            Expenses = expenses,
            Funding = funding,
            Budget = money is null ? [] : MoneyReader.Budget(money.Value.Sheet, money.Value.HeaderRow),
            Calculations = Calculations(workbook, sales),
            Checks = checks,
            Notes = notes,
        };
    }

    private static IReadOnlyList<ImportedExpense> Expenses(Journal journal, PaymentMatches matches)
    {
        return journal.Lines
            .Where(line => !matches.NotExpenses.Contains(line))
            .Select(line => new ImportedExpense
            {
                Date = line.Date,
                Name = line.Name,
                Supplier = line.Detail,
                Category = CategoryGuess.For(line.Name, line.Detail),
                Amount = line.Amount,
                Currency = line.Currency,
                IsConstruction = line.IsConstruction,
                PaidBy = line.PaidBy,
                Note = line.Remark,
                Source = $"{journal.Sheet.Name}!{line.Row}",
            })
            .ToList();
    }

    private static IReadOnlyList<ImportedCalculation> Calculations(Workbook workbook, ImportedSales? sales)
    {
        var calculations = new List<ImportedCalculation>();
        if (sales?.UtilityFund is { } fund)
        {
            calculations.Add(fund);
        }

        if (SheetFinder.Sums(workbook) is { } sums)
        {
            calculations.AddRange(SumsReader.Read(sums));
        }

        return calculations;
    }

    private static void AddUndatedNote(IReadOnlyList<ImportedUnit> units, List<ImportNote> notes)
    {
        var undated = units.SelectMany(u => u.Deal?.Payments ?? []).Where(p => p.Date is null).ToList();
        if (undated.Count > 0)
        {
            notes.Add(new ImportNote
            {
                Kind = ImportNoteKind.PaymentsWithoutDate,
                Amount = undated.Sum(p => p.Amount),
                Currency = Currency.USD,
                Count = undated.Count,
            });
        }
    }
}
