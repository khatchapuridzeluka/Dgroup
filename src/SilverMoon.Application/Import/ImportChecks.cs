using SilverMoon.Application.Contracts;
using SilverMoon.Application.Models;
using SilverMoon.Domain.Common;
using SilverMoon.Domain.Funding;
using SilverMoon.Domain.Sales;

namespace SilverMoon.Application.Import;

/// <summary>Puts the workbook's own totals next to the totals of what was read from it.</summary>
internal static class ImportChecks
{
    public static IEnumerable<ImportCheck> OfJournal(Journal journal, IReadOnlyList<ImportedExpense> expenses, PaymentMatches matches)
    {
        var columns = new[]
        {
            (Kind: ImportCheckKind.ConstructionGel, Column: 'E', Currency: Currency.GEL, IsConstruction: true, Buyers: 0m, Utilities: 0m),
            (Kind: ImportCheckKind.ConstructionUsd, Column: 'F', Currency: Currency.USD, IsConstruction: true, Buyers: 0m, Utilities: 0m),
            (Kind: ImportCheckKind.OtherUsd, Column: 'G', Currency: Currency.USD, IsConstruction: false, Buyers: matches.BuyersUsd, Utilities: 0m),
            (Kind: ImportCheckKind.OtherGel, Column: 'H', Currency: Currency.GEL, IsConstruction: false, Buyers: matches.BuyersGel,
                Utilities: matches.UtilitiesGel),
        };
        foreach (var column in columns)
        {
            if (journal.Sheet.Number(column.Column, journal.TotalsRow) is not { } written)
            {
                continue;
            }

            var inColumn = journal.Lines.Where(l => l.Currency == column.Currency && l.IsConstruction == column.IsConstruction).Sum(l => l.Amount);
            yield return Check(column.Kind, journal.Sheet.Address(column.Column, journal.TotalsRow), column.Currency, written,
                expenses.Where(e => e.Currency == column.Currency && e.IsConstruction == column.IsConstruction).Sum(e => e.Amount),
                (ImportReason.FormulaMissesRows, inColumn - Money.Round(written)),
                (ImportReason.BuyerPayments, -column.Buyers),
                (ImportReason.BuyerUtilities, -column.Utilities));
        }
    }

    public static IEnumerable<ImportCheck> OfSales(ImportedSales sales, IReadOnlyList<ImportedUnit> units)
    {
        var sheet = sales.Sheet;
        var checks = new List<ImportCheck>();
        for (var row = 1; row <= Math.Min(sheet.LastRow, 20); row++)
        {
            if (sheet.Words('N', row) == "ბინა")
            {
                var deals = Sold(units, UnitType.Apartment);
                Add(ImportCheckKind.ApartmentSales, 'O', row, Currency.USD, deals.Sum(d => d.Price));
                Add(ImportCheckKind.ApartmentPaid, 'O', row + 1, Currency.USD, deals.Sum(d => d.Paid));
                Add(ImportCheckKind.ApartmentRemaining, 'O', row + 2, Currency.USD, deals.Sum(d => d.Price - d.Paid));
            }
            else if (sheet.Words('N', row)?.StartsWith("კომერც", StringComparison.Ordinal) == true)
            {
                var deals = Sold(units, UnitType.Commercial);
                Add(ImportCheckKind.CommercialSales, 'O', row, Currency.USD, deals.Sum(d => d.Price));
                Add(ImportCheckKind.CommercialPaid, 'O', row + 1, Currency.USD, deals.Sum(d => d.Paid));
            }
        }

        var all = units.Select(u => u.Deal).OfType<ImportedDeal>().ToList();
        if (sales.BankTotalRow is { } bankRow)
        {
            Add(ImportCheckKind.Bank, 'S', bankRow, Currency.USD, all.Sum(d => d.BankAmount ?? 0),
                (ImportReason.WithoutName, -sales.BankWithoutName));
        }

        if (sales.Register is { BankPlanned: { } planned, BankPlannedCell: { } cell })
        {
            checks.Add(Check(ImportCheckKind.BankPlanned, cell, Currency.USD, planned, all.Sum(d => d.BankPlanned ?? 0)));
        }

        if (sales.AccountingTotalsRow is { } totals)
        {
            Add(ImportCheckKind.Utilities, 'F', totals, Currency.GEL, all.Where(d => d.IsUtilityFeePaid).Sum(d => d.UtilityFee ?? 0));
            Add(ImportCheckKind.VatPaid, 'H', totals, Currency.GEL, all.Sum(d => d.VatPaid ?? 0));
            Add(ImportCheckKind.VatPending, 'K', totals, Currency.GEL, all.Sum(d => d.VatPending ?? 0));
        }

        return checks;

        void Add(
            ImportCheckKind kind, char column, int row, Currency currency, decimal imported,
            params (ImportReason Reason, decimal Amount)[] differences)
        {
            if (sheet.Number(column, row) is { } written)
            {
                checks.Add(Check(kind, sheet.Address(column, row), currency, written, imported, differences));
            }
        }
    }

    public static IEnumerable<ImportCheck> OfMoney(WorkbookSheet sheet, int headerRow, IReadOnlyList<ImportedFundingSource> funding)
    {
        var row = MoneyReader.TotalsRow(headerRow);
        var entries = funding.SelectMany(f => f.Entries).ToList();
        var written = Sum(sheet, row, 'C', 'D', 'E');
        if (written is not null)
        {
            yield return Check(ImportCheckKind.Funding, $"{sheet.Name}!C{row}:E{row}", Currency.USD, written.Value,
                entries.Where(e => e.Type == FundingEntryType.Contribution).Sum(e => e.Amount)
                - entries.Where(e => e.Type == FundingEntryType.Return).Sum(e => e.Amount));
        }

        var interest = Sum(sheet, row, 'I', 'J', 'K');
        if (interest is not null)
        {
            yield return Check(ImportCheckKind.Interest, $"{sheet.Name}!I{row}:K{row}", Currency.USD, interest.Value,
                entries.Where(e => e.Type == FundingEntryType.Interest).Sum(e => e.Amount));
        }
    }

    private static decimal? Sum(WorkbookSheet sheet, int row, params char[] columns)
    {
        return columns.Any(c => sheet.Number(c, row) is null) ? null : columns.Sum(c => sheet.Number(c, row));
    }

    private static List<ImportedDeal> Sold(IReadOnlyList<ImportedUnit> units, UnitType type)
    {
        return units.Where(u => u.Type == type && u.Deal?.Kind == DealKind.Sale).Select(u => u.Deal!).ToList();
    }

    private static ImportCheck Check(
        ImportCheckKind kind, string cell, Currency currency, decimal written, decimal imported,
        params (ImportReason Reason, decimal Amount)[] differences)
    {
        var workbook = Money.Round(written);
        var known = differences
            .Where(d => d.Amount != 0)
            .Select(d => new ImportDifference { Reason = d.Reason, Amount = d.Amount })
            .ToList();
        return new ImportCheck
        {
            Kind = kind,
            Cell = cell,
            Currency = currency,
            Workbook = workbook,
            Imported = imported,
            Differences = known,
            IsExplained = workbook + known.Sum(d => d.Amount) == imported,
        };
    }
}
