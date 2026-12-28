using System.Globalization;
using SilverMoon.Application.Contracts;
using SilverMoon.Application.Interfaces;
using SilverMoon.Application.Interfaces.Services;
using SilverMoon.Application.Models;
using SilverMoon.Domain.Common;
using SilverMoon.Domain.Expenses;
using SilverMoon.Domain.Funding;
using SilverMoon.Domain.Projects;
using SilverMoon.Domain.Sales;

namespace SilverMoon.Application.Services;

public class ExportService : IExportService
{
    private readonly IProjectStore _projects;
    private readonly IExpenseStore _expenses;
    private readonly IExpenseCategoryStore _categories;
    private readonly IUnitService _units;
    private readonly IDealService _deals;
    private readonly IFundingService _funding;
    private readonly IBudgetService _budget;
    private readonly ICalculationService _calculations;
    private readonly IExchangeRateStore _rates;
    private readonly IWorkbookWriter _writer;
    private readonly TimeProvider _timeProvider;

    public ExportService(
        IProjectStore projects, IExpenseStore expenses, IExpenseCategoryStore categories, IUnitService units, IDealService deals,
        IFundingService funding, IBudgetService budget, ICalculationService calculations, IExchangeRateStore rates,
        IWorkbookWriter writer, TimeProvider timeProvider)
    {
        _projects = projects;
        _expenses = expenses;
        _categories = categories;
        _units = units;
        _deals = deals;
        _funding = funding;
        _budget = budget;
        _calculations = calculations;
        _rates = rates;
        _writer = writer;
        _timeProvider = timeProvider;
    }

    public async Task<ExportedFile> ExportProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var project = await _projects.GetAsync(projectId, cancellationToken);
        var rates = await _rates.ForAsync(project, cancellationToken);
        var units = await _units.GetAllAsync(projectId, cancellationToken);
        var deals = await _deals.GetAllAsync(projectId, cancellationToken);
        var sheets = new List<ExportSheet>
        {
            await ExpenseSheetAsync(projectId, new ExpenseQuery { Ascending = true }, rates.Latest, cancellationToken),
            UnitSheet(units.Units),
            DealSheet(deals.Deals),
            PaymentSheet(deals.Deals),
            FundingSheet(await _funding.GetAsync(projectId, cancellationToken), rates),
            BudgetSheet(await _budget.GetAsync(projectId, cancellationToken)),
            CalculationSheet(await _calculations.GetAllAsync(projectId, cancellationToken)),
        };
        return File(project, project.Name, sheets);
    }

    public async Task<ExportedFile> ExportExpensesAsync(Guid projectId, ExpenseQuery query, CancellationToken cancellationToken = default)
    {
        var project = await _projects.GetAsync(projectId, cancellationToken);
        var rates = await _rates.ForAsync(project, cancellationToken);
        var sheet = await ExpenseSheetAsync(projectId, query, rates.Latest, cancellationToken);
        return File(project, $"{project.Name} ხარჯები", [sheet]);
    }

    private static ExportSheet UnitSheet(IReadOnlyList<UnitResponse> units)
    {
        return new ExportSheet
        {
            Name = "ბინები",
            Columns =
            [
                new ExportColumn { Title = "ტიპი", Width = 16 },
                new ExportColumn { Title = "ნომერი", Width = 9, Format = ExportFormat.Whole },
                new ExportColumn { Title = "სართული", Width = 10, Format = ExportFormat.Whole },
                new ExportColumn { Title = "ფართი, მ²", Width = 12, Format = ExportFormat.Amount, HasTotal = true },
                new ExportColumn { Title = "ფასი, $", Width = 14, Format = ExportFormat.Amount, HasTotal = true },
                new ExportColumn { Title = "$ მ²-ზე", Width = 11, Format = ExportFormat.Amount },
                new ExportColumn { Title = "სტატუსი", Width = 16 },
                new ExportColumn { Title = "მყიდველი", Width = 26 },
                new ExportColumn { Title = "დარჩენილი, $", Width = 14, Format = ExportFormat.Amount, HasTotal = true },
                new ExportColumn { Title = "შენიშვნა", Width = 30 },
            ],
            Rows = units
                .Select(u => Row(TypeName(u.Type), u.Number, u.Floor, u.Area, u.Price, u.PricePerM2, StatusName(u.Status), u.BuyerName, u.Remaining,
                    u.Note))
                .ToList(),
        };
    }

    private static ExportSheet DealSheet(IReadOnlyList<DealResponse> deals)
    {
        return new ExportSheet
        {
            Name = "გაყიდვები",
            Columns =
            [
                new ExportColumn { Title = "ბინა", Width = 20 },
                new ExportColumn { Title = "მყიდველი", Width = 26 },
                new ExportColumn { Title = "ტელეფონი", Width = 16 },
                new ExportColumn { Title = "სახე", Width = 14 },
                new ExportColumn { Title = "ფასი, $", Width = 14, Format = ExportFormat.Amount, HasTotal = true },
                new ExportColumn { Title = "გადახდილი, $", Width = 14, Format = ExportFormat.Amount, HasTotal = true },
                new ExportColumn { Title = "დარჩენილი, $", Width = 14, Format = ExportFormat.Amount, HasTotal = true },
                new ExportColumn { Title = "იპოთეკა", Width = 10 },
                new ExportColumn { Title = "გაფორმებული", Width = 14 },
                new ExportColumn { Title = "ბანკში, $", Width = 14, Format = ExportFormat.Amount, HasTotal = true },
                new ExportColumn { Title = "ბანკში დაგეგმილი, $", Width = 20, Format = ExportFormat.Amount, HasTotal = true },
                new ExportColumn { Title = "კომუნალური, ₾", Width = 16, Format = ExportFormat.Amount, HasTotal = true },
                new ExportColumn { Title = "კომუნალური გადახდილია", Width = 24 },
                new ExportColumn { Title = "დღგ გადახდილი, ₾", Width = 18, Format = ExportFormat.Amount, HasTotal = true },
                new ExportColumn { Title = "დღგ როდის", Width = 14 },
                new ExportColumn { Title = "დღგ დარჩენილი, ₾", Width = 18, Format = ExportFormat.Amount, HasTotal = true },
                new ExportColumn { Title = "შენიშვნა", Width = 34 },
            ],
            Rows = deals
                .Select(d => Row(UnitName(d), d.BuyerName, d.Phone, KindName(d.Kind), d.Price, d.Paid, d.Remaining, Yes(d.IsMortgage),
                    Yes(d.IsRegistered), d.Accounting.BankAmount, d.Accounting.BankPlanned, d.Accounting.UtilityFee,
                    Yes(d.Accounting.IsUtilityFeePaid), d.Accounting.VatPaid, d.Accounting.VatPeriod, d.Accounting.VatPending, d.Note))
                .ToList(),
        };
    }

    private static ExportSheet PaymentSheet(IReadOnlyList<DealResponse> deals)
    {
        return new ExportSheet
        {
            Name = "გადახდები",
            Columns =
            [
                new ExportColumn { Title = "თარიღი", Width = 12, Format = ExportFormat.Date },
                new ExportColumn { Title = "ბინა", Width = 20 },
                new ExportColumn { Title = "მყიდველი", Width = 26 },
                new ExportColumn { Title = "თანხა, $", Width = 14, Format = ExportFormat.Amount, HasTotal = true },
                new ExportColumn { Title = "მეთოდი", Width = 14 },
                new ExportColumn { Title = "შენიშვნა", Width = 34 },
                new ExportColumn { Title = "ექსელში", Width = 28 },
            ],
            Rows = deals
                .SelectMany(d => d.Payments.Select(p => Row(p.Date, UnitName(d), d.BuyerName, p.Amount, MethodName(p.Method), p.Note, p.Source)))
                .ToList(),
        };
    }

    private static ExportSheet FundingSheet(FundingOverviewResponse funding, UsdRates rates)
    {
        return new ExportSheet
        {
            Name = "პარტნიორები და ბანკი",
            Columns =
            [
                new ExportColumn { Title = "სახელი", Width = 20 },
                new ExportColumn { Title = "თარიღი", Width = 12, Format = ExportFormat.Date },
                new ExportColumn { Title = "თანხა", Width = 14, Format = ExportFormat.Amount },
                new ExportColumn { Title = "ვალუტა", Width = 9 },
                new ExportColumn { Title = "შემოტანილი, $", Width = 16, Format = ExportFormat.Amount, HasTotal = true },
                new ExportColumn { Title = "დაბრუნებული, $", Width = 16, Format = ExportFormat.Amount, HasTotal = true },
                new ExportColumn { Title = "პროცენტი, $", Width = 16, Format = ExportFormat.Amount, HasTotal = true },
                new ExportColumn { Title = "შენიშვნა", Width = 34 },
            ],
            Rows = funding.Sources
                .SelectMany(s => s.Entries.Select(e => Row(s.Name, e.Date, e.Amount, Symbol(e.Currency), In(e, FundingEntryType.Contribution),
                    In(e, FundingEntryType.Return), In(e, FundingEntryType.Interest), e.Note)))
                .ToList(),
        };

        decimal? In(FundingEntryResponse entry, FundingEntryType type)
        {
            return entry.Type == type ? Money.InUsd(entry.Amount, entry.Currency, rates.On(entry.Date)) : null;
        }
    }

    private static ExportSheet BudgetSheet(BudgetResponse budget)
    {
        return new ExportSheet
        {
            Name = "ბიუჯეტი",
            Columns =
            [
                new ExportColumn { Title = "დასახელება", Width = 30 },
                new ExportColumn { Title = "ვალუტა", Width = 9 },
                new ExportColumn { Title = "დაგეგმილი", Width = 14, Format = ExportFormat.Amount },
                new ExportColumn { Title = "დახარჯული", Width = 14, Format = ExportFormat.Amount },
                new ExportColumn { Title = "დარჩენილი", Width = 14, Format = ExportFormat.Amount },
                new ExportColumn { Title = "შენიშვნა", Width = 34 },
            ],
            Rows = budget.Items.Select(b => Row(b.Name, Symbol(b.Currency), b.Amount, b.Spent, b.Remaining, b.Note)).ToList(),
        };
    }

    private static ExportSheet CalculationSheet(IReadOnlyList<CalculationResponse> calculations)
    {
        return new ExportSheet
        {
            Name = "გათვლები",
            Columns =
            [
                new ExportColumn { Title = "გათვლა", Width = 28 },
                new ExportColumn { Title = "დასახელება", Width = 34 },
                new ExportColumn { Title = "ვალუტა", Width = 9 },
                new ExportColumn { Title = "თანხა", Width = 14, Format = ExportFormat.Amount },
            ],
            Rows = calculations
                .SelectMany(c => c.Lines
                    .Select(l => Row(c.Name, l.Name, Symbol(c.Currency), l.Amount))
                    .Append(Row(c.Name, "ჯამი", Symbol(c.Currency), c.Total)))
                .ToList(),
        };
    }

    private static IReadOnlyList<object?> Row(params object?[] values)
    {
        return values;
    }

    private static string UnitName(DealResponse deal)
    {
        return Unit.Label(deal.UnitType, deal.UnitNumber);
    }

    private static string? Yes(bool value)
    {
        return value ? "კი" : null;
    }

    private static string Symbol(Currency currency)
    {
        return currency == Currency.USD ? "$" : "₾";
    }

    private static string TypeName(UnitType type)
    {
        return type switch
        {
            UnitType.Commercial => "კომერციული",
            UnitType.Parking => "ავტოსადგომი",
            _ => "ბინა",
        };
    }

    private static string StatusName(UnitStatus status)
    {
        return status switch
        {
            UnitStatus.Sold => "გაყიდული",
            UnitStatus.Reserved => "დაჯავშნული",
            UnitStatus.Barter => "ბარტერი",
            _ => "თავისუფალი",
        };
    }

    private static string KindName(DealKind kind)
    {
        return kind switch
        {
            DealKind.Reservation => "ჯავშანი",
            DealKind.Barter => "ბარტერი",
            _ => "გაყიდვა",
        };
    }

    private static string? MethodName(PaymentMethod? method)
    {
        return method switch
        {
            PaymentMethod.Cash => "ნაღდი",
            PaymentMethod.Transfer => "გადარიცხვა",
            PaymentMethod.Card => "ბარათი",
            PaymentMethod.Mortgage => "იპოთეკა",
            _ => null,
        };
    }

    private async Task<ExportSheet> ExpenseSheetAsync(
        Guid projectId, ExpenseQuery query, decimal usdRate, CancellationToken cancellationToken)
    {
        var categories = (await _categories.GetAllAsync(projectId, cancellationToken)).ToDictionary(c => c.Id, c => c.Name);
        var expenses = await _expenses.GetAllAsync(projectId, query, usdRate, cancellationToken);
        return new ExportSheet
        {
            Name = "ხარჯები",
            Columns =
            [
                new ExportColumn { Title = "თარიღი", Width = 12, Format = ExportFormat.Date },
                new ExportColumn { Title = "დასახელება", Width = 30 },
                new ExportColumn { Title = "კომპანია / დეტალი", Width = 28 },
                new ExportColumn { Title = "კატეგორია", Width = 28 },
                new ExportColumn { Title = "სამშენებლო, ₾", Width = 16, Format = ExportFormat.Amount, HasTotal = true },
                new ExportColumn { Title = "სამშენებლო, $", Width = 16, Format = ExportFormat.Amount, HasTotal = true },
                new ExportColumn { Title = "სხვა, $", Width = 14, Format = ExportFormat.Amount, HasTotal = true },
                new ExportColumn { Title = "სხვა, ₾", Width = 14, Format = ExportFormat.Amount, HasTotal = true },
                new ExportColumn { Title = "მეთოდი", Width = 14 },
                new ExportColumn { Title = "ვინ გადაიხადა", Width = 16 },
                new ExportColumn { Title = "შენიშვნა", Width = 34 },
                new ExportColumn { Title = "ექსელში", Width = 16 },
            ],
            Rows = expenses
                .Select(e => Row(e.Date, e.Name, e.Supplier, categories.GetValueOrDefault(e.CategoryId), In(e, Currency.GEL, true),
                    In(e, Currency.USD, true), In(e, Currency.USD, false), In(e, Currency.GEL, false), MethodName(e.Method), e.PaidBy, e.Note,
                    e.Source))
                .ToList(),
        };

        static decimal? In(Expense expense, Currency currency, bool isConstruction)
        {
            return expense.Currency == currency && expense.IsConstruction == isConstruction ? expense.Amount : null;
        }
    }

    private ExportedFile File(Project project, string name, IReadOnlyList<ExportSheet> sheets)
    {
        var today = _timeProvider.GetLocalNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var safe = string.Concat((string.IsNullOrWhiteSpace(name) ? project.Id.ToString() : name).Split(Path.GetInvalidFileNameChars()));
        return new ExportedFile { Name = $"{safe} {today}.xlsx", Content = _writer.Write(sheets) };
    }
}
