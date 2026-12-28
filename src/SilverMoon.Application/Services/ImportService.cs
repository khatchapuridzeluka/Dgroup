using System.Globalization;
using SilverMoon.Application.Contracts;
using SilverMoon.Application.Import;
using SilverMoon.Application.Interfaces;
using SilverMoon.Application.Interfaces.Services;
using SilverMoon.Application.Models;
using SilverMoon.Domain.Activity;
using SilverMoon.Domain.Budget;
using SilverMoon.Domain.Calculations;
using SilverMoon.Domain.Common;
using SilverMoon.Domain.Expenses;
using SilverMoon.Domain.Funding;
using SilverMoon.Domain.Projects;
using SilverMoon.Domain.Sales;

namespace SilverMoon.Application.Services;

public class ImportService : IImportService
{
    private readonly IWorkbookReader _reader;
    private readonly IImportStore _store;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    public ImportService(IWorkbookReader reader, IImportStore store, ICurrentUser currentUser, TimeProvider timeProvider)
    {
        _reader = reader;
        _store = store;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public ImportPreviewResponse Preview(Stream file)
    {
        var workbook = WorkbookParser.Parse(_reader.Read(file));
        var sales = workbook.Units.Select(u => u.Deal).OfType<ImportedDeal>().Where(d => d.Kind == DealKind.Sale).ToList();
        return new ImportPreviewResponse
        {
            Name = workbook.Project.Name ?? "",
            UsdRate = Project.DefaultUsdRate,
            Address = workbook.Project.Address,
            CadastralCode = workbook.Project.CadastralCode,
            Company = workbook.Project.Company,
            Counts = Counts(workbook),
            Expenses = MoneyTotals.Of(
                workbook.Expenses.Select(e => new ExpenseTotal { Date = e.Date, Currency = e.Currency, Count = 1, Amount = e.Amount }),
                new UsdRates([], Project.DefaultUsdRate)),
            Sales = sales.Sum(d => d.Price),
            Paid = sales.Sum(d => d.Paid),
            Remaining = sales.Sum(d => Math.Max(0, d.Price - d.Paid)),
            Checks = workbook.Checks,
            Notes = workbook.Notes,
        };
    }

    public async Task<ProjectResponse> ImportAsync(
        Stream file, string fileName, ImportRequest request, CancellationToken cancellationToken = default)
    {
        var workbook = WorkbookParser.Parse(_reader.Read(file));
        var now = _timeProvider.GetUtcNow();
        var project = new Project(Guid.CreateVersion7(now), ProjectService.CheckName(request.Name), workbook.Project.Address,
            workbook.Project.CadastralCode, workbook.Project.Company, workbook.Project.TaxId, ProjectService.CheckRate(request.UsdRate),
            workbook.Project.BankTarget);
        var records = Records(workbook, project, now);
        var counts = Counts(workbook);
        var entry = new ActivityEntry(Guid.CreateVersion7(now), project.Id, now, _currentUser.Name, ActivityAction.Imported, RecordType.Project,
            project.Id, Path.GetFileName(fileName),
            [
                Count(nameof(counts.Expenses), counts.Expenses),
                Count("Units", counts.Apartments + counts.Commercial + counts.Parking),
                Count(nameof(counts.Deals), counts.Deals),
                Count(nameof(counts.Payments), counts.Payments),
                Count(nameof(counts.FundingEntries), counts.FundingEntries),
                Count(nameof(counts.BudgetItems), counts.BudgetItems),
                Count(nameof(counts.Calculations), counts.Calculations),
            ]);
        await _store.SaveAsync(records, entry, cancellationToken);
        return ProjectService.ToResponse(project);
    }

    private static FieldChange Count(string field, int count)
    {
        return new FieldChange { Field = field, New = count.ToString(CultureInfo.InvariantCulture) };
    }

    private static ImportCounts Counts(ImportedWorkbook workbook)
    {
        var payments = workbook.Units.SelectMany(u => u.Deal?.Payments ?? []).ToList();
        return new ImportCounts
        {
            Apartments = workbook.Units.Count(u => u.Type == UnitType.Apartment),
            Commercial = workbook.Units.Count(u => u.Type == UnitType.Commercial),
            Parking = workbook.Units.Count(u => u.Type == UnitType.Parking),
            Deals = workbook.Units.Count(u => u.Deal is not null),
            Payments = payments.Count,
            PaymentsWithDate = payments.Count(p => p.Date is not null),
            Expenses = workbook.Expenses.Count,
            FundingSources = workbook.Funding.Count,
            FundingEntries = workbook.Funding.Sum(f => f.Entries.Count),
            BudgetItems = workbook.Budget.Count,
            Calculations = workbook.Calculations.Count,
        };
    }

    private static List<TrackedRecord> Records(ImportedWorkbook workbook, Project project, DateTimeOffset now)
    {
        var counts = Counts(workbook);
        var ids = new RecordIdSequence(now, DefaultCategories.All.Count + workbook.Units.Count + counts.Deals + counts.Payments
                                            + counts.Expenses + counts.FundingSources + counts.FundingEntries + counts.BudgetItems
                                            + counts.Calculations);
        var records = new List<TrackedRecord> { project };
        var categories = ProjectService.CreateCategories(project.Id, ids);
        records.AddRange(categories);
        records.AddRange(workbook.Units.SelectMany(unit => SalesRecords(unit, project.Id, ids)));
        var byKey = categories.ToDictionary(c => c.Key!, c => c.Id);
        records.AddRange(workbook.Expenses.Select(e => new Expense(ids.Next(), project.Id, e.Date, Cut(e.Name, Expense.MaxNameLength)!,
            Cut(e.Supplier, Expense.MaxSupplierLength), byKey[e.Category], e.Amount, e.Currency, e.IsConstruction, method: null, e.PaidBy,
            Cut(e.Note, Expense.MaxNoteLength), e.Source)));
        records.AddRange(workbook.Funding.SelectMany((source, index) => FundingRecords(source, index + 1, project.Id, ids)));
        records.AddRange(workbook.Budget.Select((item, index) => new BudgetItem(ids.Next(), project.Id, index + 1,
            Cut(item.Name, BudgetItem.MaxNameLength)!, item.Amount, Currency.USD, BudgetStatus.Planned, item.Match, note: null)));
        records.AddRange(workbook.Calculations.Select((sum, index) => new Calculation(ids.Next(), project.Id, index + 1,
            Cut(sum.Name, Calculation.MaxNameLength)!, sum.Currency, note: null, sum.Lines)));
        return records;
    }

    private static IEnumerable<TrackedRecord> SalesRecords(ImportedUnit imported, Guid projectId, RecordIdSequence ids)
    {
        var unit = new Unit(ids.Next(), projectId, imported.Type, imported.Number, imported.Floor, imported.Area, imported.Price, note: null);
        yield return unit;
        if (imported.Deal is not { } sold)
        {
            yield break;
        }

        var deal = new Deal(ids.Next(), projectId, unit.Id, sold.Kind, Cut(sold.BuyerName, Deal.MaxBuyerLength)!,
            Cut(sold.Phone, Deal.MaxPhoneLength), sold.Price, signedOn: null, sold.IsMortgage, sold.IsRegistered,
            Cut(sold.Note, Deal.MaxNoteLength));
        deal.SetAccounting(sold.BankAmount, sold.BankPlanned, sold.UtilityFee, sold.IsUtilityFeePaid, sold.VatPaid,
            Cut(sold.VatPeriod, Deal.MaxVatPeriodLength), sold.VatPending);
        yield return deal;
        foreach (var payment in sold.Payments)
        {
            yield return new Payment(ids.Next(), projectId, deal.Id, payment.Amount, payment.Date, method: null,
                Cut(payment.Note, Payment.MaxNoteLength), Cut(payment.Source, Payment.MaxSourceLength));
        }
    }

    private static IEnumerable<TrackedRecord> FundingRecords(
        ImportedFundingSource imported, int position, Guid projectId, RecordIdSequence ids)
    {
        var source = new FundingSource(ids.Next(), projectId, position, Cut(imported.Name, FundingSource.MaxNameLength)!, imported.Kind,
            sharePercent: null, interestRate: null, note: null);
        yield return source;
        foreach (var entry in imported.Entries)
        {
            yield return new FundingEntry(ids.Next(), projectId, source.Id, entry.Type, entry.Amount, Currency.USD, entry.Date,
                Cut(entry.Note, FundingEntry.MaxNoteLength), Cut(entry.Source, FundingEntry.MaxSourceLength));
        }
    }

    private static string? Cut(string? text, int length)
    {
        return text is null || text.Length <= length ? text : text[..length];
    }
}
