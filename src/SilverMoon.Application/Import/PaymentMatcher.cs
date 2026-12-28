using SilverMoon.Application.Contracts;
using SilverMoon.Domain.Common;
using SilverMoon.Domain.Projects;

namespace SilverMoon.Application.Import;

/// <summary>
/// The sales sheet has the payments but not their dates; the journal has many of them with a date, written among the other
/// expenses as "მე 3 სართული 71.6კვ" or "დანელიამ". Each is matched by its amount and by the floor, area or name in its
/// text. What is matched is the date of a payment and not an expense.
/// </summary>
internal class PaymentMatcher
{
    private const decimal CentTolerance = 0.5m;
    private const decimal RateTolerance = 0.03m;

    private readonly Journal _journal;
    private readonly List<ImportedUnit> _units;
    private readonly List<ImportNote> _notes;
    private readonly HashSet<JournalLine> _notExpenses = new(ReferenceEqualityComparer.Instance);
    private decimal _buyersUsd;
    private decimal _buyersGel;
    private decimal _utilitiesGel;

    private PaymentMatcher(Journal journal, IReadOnlyList<ImportedUnit> units, List<ImportNote> notes)
    {
        _journal = journal;
        _units = units.ToList();
        _notes = notes;
    }

    public static PaymentMatches Match(Journal journal, IReadOnlyList<ImportedUnit> units, List<ImportNote> notes)
    {
        return new PaymentMatcher(journal, units, notes).Run();
    }

    private PaymentMatches Run()
    {
        for (var i = 0; i < _journal.Lines.Count; i++)
        {
            var line = _journal.Lines[i];
            if (line.Amount == 0)
            {
                ReadRemark(i);
            }
            else if (!line.IsConstruction)
            {
                ReadAmount(line);
            }
            else if (PaymentWords.SaysBrought(line.Remark))
            {
                Find(BuyerClues.Read(line.Remark!), PaymentWords.Dollars(line.Remark), line);
            }
        }

        return new PaymentMatches
        {
            Units = _units,
            NotExpenses = _notExpenses,
            BuyersUsd = _buyersUsd,
            BuyersGel = _buyersGel,
            UtilitiesGel = _utilitiesGel,
        };
    }

    /// <summary>A line among the other expenses that may be money from a buyer.</summary>
    private void ReadAmount(JournalLine line)
    {
        var clues = BuyerClues.Read(line.Text);
        if (PaymentWords.IsAboutUtilities(line.Text) && clues.Find(_units) is { } payer)
        {
            _utilitiesGel += line.Currency == Currency.GEL ? line.Amount : 0;
            Leave(line, ImportNoteKind.BuyerUtility, _units[payer]);
            return;
        }

        var unit = line.Currency == Currency.USD ? Find(clues, [line.Amount], line) : Find(clues, line.Amount, line);
        if (unit is null && !clues.IsAboutUnit)
        {
            return;
        }

        if (line.Currency == Currency.USD)
        {
            _buyersUsd += line.Amount;
        }
        else
        {
            _buyersGel += line.Amount;
        }

        Leave(line, unit is null ? ImportNoteKind.BuyerPaymentNotFound : ImportNoteKind.BuyerPayment, unit);
    }

    /// <summary>A line without an amount may only say that a buyer brought money, with the amount in the remarks around it.</summary>
    private void ReadRemark(int index)
    {
        var line = _journal.Lines[index];
        var clues = BuyerClues.Read($"{line.Text} {line.Remark}");
        var isBuyer = BuyerClues.Read(line.Text).Find(_units) is not null && !PaymentWords.IsAboutInterest(line.Text);
        if (!isBuyer && !clues.IsAboutUnit && !PaymentWords.SaysBrought(line.Remark))
        {
            _notes.Add(new ImportNote { Kind = ImportNoteKind.AmountMissing, Cell = _journal.Sheet.Address('C', line.Row), Before = line.Text });
            return;
        }

        var around = _journal.Lines.Where(l => Math.Abs(l.Row - line.Row) <= 1).SelectMany(l => PaymentWords.Dollars(l.Remark)).ToList();
        var amounts = around.Concat(around.Zip(around.Skip(1), (a, b) => a + b)).OrderDescending().ToList();
        var unit = Find(clues, amounts, line);
        Leave(line, unit is null ? ImportNoteKind.SaleRemark : ImportNoteKind.BuyerPayment, unit);
    }

    private void Leave(JournalLine line, ImportNoteKind kind, ImportedUnit? unit)
    {
        _notExpenses.Add(line);
        _notes.Add(new ImportNote
        {
            Kind = kind,
            Cell = _journal.Sheet.Address('C', line.Row),
            Before = line.Remark is null ? line.Text : $"{line.Text} ({line.Remark})",
            After = unit?.Deal is null ? null : $"{unit.Label}, {unit.Deal.BuyerName}",
            Amount = line.Amount == 0 ? null : line.Amount,
            Currency = line.Amount == 0 ? null : line.Currency,
        });
    }

    /// <summary>Finds the payment with one of the amounts, in dollars, and gives it the line's date.</summary>
    private ImportedUnit? Find(BuyerClues clues, IReadOnlyList<decimal> amounts, JournalLine line)
    {
        return amounts
            .Select(amount => Find(clues, line, payment => Math.Abs(payment - amount) <= CentTolerance))
            .FirstOrDefault(unit => unit is not null);
    }

    /// <summary>Finds a payment that was brought in lari, at about the usual rate.</summary>
    private ImportedUnit? Find(BuyerClues clues, decimal gel, JournalLine line)
    {
        var usd = gel / Project.DefaultUsdRate;
        return Find(clues, line, payment => Math.Abs(payment - usd) <= usd * RateTolerance);
    }

    private ImportedUnit? Find(BuyerClues clues, JournalLine line, Func<decimal, bool> isAmount)
    {
        var candidates = _units
            .Select((unit, index) => (Index: index, Score: clues.Score(unit), Payments: Undated(unit, isAmount)))
            .Where(c => c.Score > 0 && c.Payments.Count > 0)
            .OrderByDescending(c => c.Score)
            .ThenBy(c => clues.AreaDifference(_units[c.Index]))
            .ToList();
        if (candidates.Count == 0 || (candidates[0].Score < 3 && candidates.Count > 1))
        {
            return null;
        }

        var (found, _, payments) = candidates[0];
        var unit = _units[found];
        var dated = unit.Deal!.Payments
            .Select((payment, i) => payments.Contains(i)
                ? payment with { Date = line.Date, Note = line.Remark, Source = $"{payment.Source}, {_journal.Sheet.Address('C', line.Row)}" }
                : payment)
            .ToList();
        return _units[found] = unit with { Deal = unit.Deal with { Payments = dated } };
    }

    /// <summary>The first payment with the amount that has no date yet, or two that follow each other and make it up together.</summary>
    private static IReadOnlyList<int> Undated(ImportedUnit unit, Func<decimal, bool> isAmount)
    {
        var payments = unit.Deal?.Payments ?? [];
        for (var i = 0; i < payments.Count; i++)
        {
            if (payments[i].Date is null && isAmount(payments[i].Amount))
            {
                return [i];
            }
        }

        for (var i = 1; i < payments.Count; i++)
        {
            if (payments[i - 1].Date is null && payments[i].Date is null && isAmount(payments[i - 1].Amount + payments[i].Amount))
            {
                return [i - 1, i];
            }
        }

        return [];
    }
}
