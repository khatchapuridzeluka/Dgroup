using SilverMoon.Domain.Budget;
using SilverMoon.Domain.Calculations;
using SilverMoon.Domain.Common;
using SilverMoon.Domain.Expenses;
using SilverMoon.Domain.Funding;
using SilverMoon.Domain.Projects;
using SilverMoon.Domain.Sales;

namespace SilverMoon.Tests.Application.Fakes;

/// <summary>The tables the fake stores share. What is added is linked to its parent, as EF Core does.</summary>
public class FakeData
{
    public const decimal UsdRate = 2.5m;

    public FakeData()
    {
        Project = new Project(Guid.CreateVersion7(), "მესხის 19", null, null, null, null, UsdRate, null);
        Projects.Add(Project);
        Wages = AddCategory("ხელფასი", DefaultCategories.Wages);
        Formwork = AddCategory("ყალიბი", DefaultCategories.Formwork);
        Other = AddCategory("სხვა", DefaultCategories.Other);
        Interest = AddCategory("პროცენტი", DefaultCategories.Interest, CategoryKind.Financing);
    }

    public Project Project { get; }
    public ExpenseCategory Wages { get; }
    public ExpenseCategory Formwork { get; }
    public ExpenseCategory Other { get; }
    public ExpenseCategory Interest { get; }

    public List<Project> Projects { get; } = [];
    public List<ExpenseCategory> Categories { get; } = [];
    public List<Expense> Expenses { get; } = [];
    public List<Unit> Units { get; } = [];
    public List<Deal> Deals { get; } = [];
    public List<Payment> Payments { get; } = [];
    public List<FundingSource> Sources { get; } = [];
    public List<FundingEntry> Entries { get; } = [];
    public List<BudgetItem> Budget { get; } = [];
    public List<Calculation> Calculations { get; } = [];
    public List<ExchangeRate> Rates { get; } = [];
    public int Saves { get; set; }

    public ExpenseCategory AddCategory(string name, string? key = null, CategoryKind kind = CategoryKind.Cost)
    {
        var category = new ExpenseCategory(Guid.CreateVersion7(), Project.Id, Categories.Count + 1, name, "blue", kind, key);
        Categories.Add(category);
        return category;
    }

    public Expense AddExpense(
        string name, decimal amount, Currency currency = Currency.GEL, ExpenseCategory? category = null, string? supplier = null,
        DateOnly? date = null, bool isConstruction = true)
    {
        var expense = new Expense(Guid.CreateVersion7(), Project.Id, date ?? new DateOnly(2026, 10, 1), name, supplier, (category ?? Other).Id,
            amount, currency, isConstruction, null, null, null);
        Expenses.Add(expense);
        return expense;
    }

    public Unit AddUnit(int number, decimal? area = 50, decimal? price = 40_000, int? floor = 2, UnitType type = UnitType.Apartment)
    {
        var unit = new Unit(Guid.CreateVersion7(), Project.Id, type, number, floor, area, price, null);
        Units.Add(unit);
        return unit;
    }

    public Deal AddDeal(Unit unit, string buyer, decimal price, DealKind kind = DealKind.Sale, params decimal[] payments)
    {
        var deal = new Deal(Guid.CreateVersion7(), Project.Id, unit.Id, kind, buyer, null, price, null, false, false, null);
        Link(deal);
        foreach (var amount in payments)
        {
            Link(new Payment(Guid.CreateVersion7(), Project.Id, deal.Id, amount, new DateOnly(2026, 10, 1), null, null));
        }

        return deal;
    }

    public FundingSource AddSource(string name, FundingKind kind = FundingKind.Partner, decimal? share = null)
    {
        var source = new FundingSource(Guid.CreateVersion7(), Project.Id, Sources.Count + 1, name, kind, share, null, null);
        Sources.Add(source);
        return source;
    }

    public void Link(Deal deal)
    {
        Deals.Add(deal);
        Set(deal, nameof(Deal.Unit), Units.Single(u => u.Id == deal.UnitId));
    }

    public void Link(Payment payment)
    {
        Payments.Add(payment);
        var deal = Deals.Single(d => d.Id == payment.DealId);
        deal.AddPayment(payment);
        Set(payment, nameof(Payment.Deal), deal);
    }

    public void Link(FundingEntry entry)
    {
        Entries.Add(entry);
        var source = Sources.Single(s => s.Id == entry.SourceId);
        source.AddEntry(entry);
        Set(entry, nameof(FundingEntry.Source), source);
    }

    public IEnumerable<TrackedRecord> All()
    {
        return [.. Projects, .. Categories, .. Expenses, .. Units, .. Deals, .. Payments, .. Sources, .. Entries, .. Budget, .. Calculations];
    }

    private static void Set(object record, string property, object value)
    {
        record.GetType().GetProperty(property)!.SetValue(record, value);
    }
}
