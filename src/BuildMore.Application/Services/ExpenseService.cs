using BuildMore.Application.Contracts;
using BuildMore.Application.Exceptions;
using BuildMore.Application.Import;
using BuildMore.Application.Interfaces;
using BuildMore.Application.Interfaces.Services;
using BuildMore.Application.Models;
using BuildMore.Domain.Common;
using BuildMore.Domain.Expenses;

namespace BuildMore.Application.Services;

public class ExpenseService : IExpenseService
{
    private const int MaxPageSize = 500;
    private const int MaxRows = 2000;
    private const int MaxPasteLength = 1_000_000;
    private const int RankedCount = 12;
    private const int LargestCount = 10;

    private readonly IExpenseStore _expenses;
    private readonly IExpenseCategoryStore _categories;
    private readonly IProjectStore _projects;
    private readonly IDealStore _deals;
    private readonly IExchangeRateStore _rates;
    private readonly TimeProvider _timeProvider;

    private const string OtherName = "სხვა";

    private static readonly string[] Colors = ["blue", "teal", "green", "lime", "yellow", "orange", "red", "magenta", "purple"];

    public ExpenseService(
        IExpenseStore expenses, IExpenseCategoryStore categories, IProjectStore projects, IDealStore deals,
        IExchangeRateStore rates, TimeProvider timeProvider)
    {
        _expenses = expenses;
        _categories = categories;
        _projects = projects;
        _deals = deals;
        _rates = rates;
        _timeProvider = timeProvider;
    }

    public async Task<ExpenseListResponse> GetAsync(Guid projectId, ExpenseQuery query, CancellationToken cancellationToken = default)
    {
        var project = await _projects.GetAsync(projectId, cancellationToken);
        var rates = await _rates.ForAsync(project, cancellationToken);
        var checkedQuery = query with { Page = Math.Max(1, query.Page), PageSize = Math.Clamp(query.PageSize, 1, MaxPageSize) };
        var page = await _expenses.GetPageAsync(projectId, checkedQuery, rates.Latest, cancellationToken);
        var totals = await _expenses.GetTotalsAsync(projectId, checkedQuery, cancellationToken);

        return new ExpenseListResponse
        {
            Items = page.Items.Select(ToResponse).ToList(),
            Page = checkedQuery.Page,
            PageSize = checkedQuery.PageSize,
            Total = MoneyTotals.Of(totals, rates),
        };
    }

    public async Task<ExpenseSummaryResponse> GetSummaryAsync(Guid projectId, ExpenseQuery query, CancellationToken cancellationToken = default)
    {
        var project = await _projects.GetAsync(projectId, cancellationToken);
        var rates = await _rates.ForAsync(project, cancellationToken);
        var byCategory = await _expenses.GetCategoryTotalsAsync(projectId, query, cancellationToken);
        var suppliers = await _expenses.GetSupplierTotalsAsync(projectId, query, cancellationToken);
        var names = await _expenses.GetNameTotalsAsync(projectId, query, cancellationToken);
        var payers = await _expenses.GetPayerTotalsAsync(projectId, query, cancellationToken);
        var largest = await _expenses.GetPageAsync(projectId,
            query with { Sort = ExpenseSort.Amount, Ascending = false, Page = 1, PageSize = LargestCount }, rates.Latest, cancellationToken);
        var total = MoneyTotals.Of(byCategory, rates);
        var months = MoneyTotals.Months(byCategory, rates);

        return new ExpenseSummaryResponse
        {
            Total = total,
            MonthAverage = MoneyTotals.Average(total, months.Count),
            Months = months,
            RunningTotals = MoneyTotals.Running(months),
            Categories = MoneyTotals.Categories(byCategory, rates),
            CategoryMonths = byCategory
                .GroupBy(t => (CategoryId: t.CategoryId!.Value, Month: MoneyTotals.MonthOf(t.Date)))
                .Select(g => new CategoryMonthTotal { CategoryId = g.Key.CategoryId, Month = g.Key.Month, Total = MoneyTotals.Of(g, rates) })
                .ToList(),
            Suppliers = suppliers
                .GroupBy(t => t.Supplier!)
                .Select(g => new SupplierTotal { Supplier = g.Key, Total = MoneyTotals.Of(g, rates) })
                .OrderByDescending(s => s.Total.AllInUsd)
                .Take(RankedCount)
                .ToList(),
            Names = names
                .GroupBy(t => t.Name!)
                .Select(g => new NameTotal { Name = g.Key, Total = MoneyTotals.Of(g, rates) })
                .OrderByDescending(n => n.Total.AllInUsd)
                .Take(RankedCount)
                .ToList(),
            Payers = payers
                .GroupBy(t => t.PaidBy!)
                .Select(g => new PayerTotal { PaidBy = g.Key, Total = MoneyTotals.Of(g, rates) })
                .OrderByDescending(p => p.Total.AllInUsd)
                .Take(RankedCount)
                .ToList(),
            Construction = await OfKindAsync(projectId, query, true, rates, cancellationToken),
            Other = await OfKindAsync(projectId, query, false, rates, cancellationToken),
            Largest = largest.Items.Select(ToResponse).ToList(),
        };
    }

    public async Task<ExpenseSuggestionsResponse> GetSuggestionsAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var names = await _expenses.GetNamesAsync(projectId, cancellationToken);
        var suppliers = await _expenses.GetSupplierTotalsAsync(projectId, new ExpenseQuery(), cancellationToken);

        return new ExpenseSuggestionsResponse
        {
            Names = names
                .Select(n => new ExpenseNameSuggestion
                {
                    Name = n.Name,
                    Count = n.Count,
                    CategoryId = n.CategoryId,
                    Currency = n.Currency,
                    IsConstruction = n.IsConstruction,
                })
                .ToList(),
            Suppliers = suppliers
                .GroupBy(s => s.Supplier!)
                .OrderByDescending(g => g.Sum(s => s.Count))
                .ThenBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => g.Key)
                .ToList(),
            PaidBy = await _expenses.GetPaidByAsync(projectId, cancellationToken),
        };
    }

    public Task<ExpenseResponse> AddAsync(Guid projectId, ExpenseRequest request, CancellationToken cancellationToken = default)
    {
        return AddOneAsync(projectId, request, id: null, cancellationToken);
    }

    public Task<ExpenseResponse> AddDraftedAsync(
        Guid id, Guid projectId, ExpenseRequest request, CancellationToken cancellationToken = default)
    {
        return AddOneAsync(projectId, request, id, cancellationToken);
    }

    public async Task<PastedExpensesResponse> ReadPasteAsync(
        Guid projectId, PasteExpensesRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Text.Length > MaxPasteLength)
        {
            throw new InvalidRequestException(ErrorCode.TooManyRows, "The pasted text is too long.");
        }

        var project = await _projects.GetAsync(projectId, cancellationToken);
        var rates = await _rates.ForAsync(project, cancellationToken);
        var finder = new CategoryFinder(await _expenses.GetNamesAsync(projectId, cancellationToken));
        var buyers = (await _deals.GetAllAsync(projectId, cancellationToken)).Select(d => d.BuyerName).ToList();
        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        var pasted = PastedRows.Read(request.Text);
        var rows = pasted.Rows
            .Select(row => new PastedExpense
            {
                Row = row.Row,
                Expense = new ExpenseRequest
                {
                    Date = row.Date ?? today,
                    Name = row.Name,
                    Supplier = row.Supplier,
                    CategoryId = finder.For(row.Name),
                    Amount = row.Amount,
                    Currency = row.Currency,
                    IsConstruction = row.IsConstruction,
                    Note = row.Note,
                },
                LooksLikePayment = !row.IsConstruction && BuyerClues.Read($"{row.Name} {row.Supplier}").IsAbout(buyers),
            })
            .ToList();
        var expenses = rows.Where(r => !r.LooksLikePayment && r.Expense.Amount != 0).Select(r => r.Expense).ToList();
        return new PastedExpensesResponse
        {
            Rows = rows,
            RowsWithoutName = pasted.RowsWithoutName,
            Total = MoneyTotals.Of(
                expenses.Select(e => new ExpenseTotal { Date = e.Date, Currency = e.Currency, Count = 1, Amount = e.Amount }), rates),
        };
    }

    public async Task<ChangeSummary> AddManyAsync(Guid projectId, AddExpensesRequest request, CancellationToken cancellationToken = default)
    {
        CheckRows(request.Expenses.Count);
        await _projects.GetAsync(projectId, cancellationToken);
        var expenses = await CreateAsync(projectId, request.Expenses, cancellationToken);
        foreach (var expense in expenses)
        {
            _expenses.Add(expense);
        }

        await _expenses.SaveChangesAsync(cancellationToken);
        return new ChangeSummary { Count = expenses.Count };
    }

    public async Task<ExpenseResponse> UpdateAsync(Guid id, ExpenseRequest request, CancellationToken cancellationToken = default)
    {
        var expense = await FindAsync(id, cancellationToken);
        var categories = await _categories.GetAllAsync(expense.ProjectId, cancellationToken);
        Validate(request, categories.Select(c => c.Id).ToHashSet(), mayHaveNoAmount: expense.Amount == 0);
        var named = Named(expense.ProjectId, request, categories.ToList());
        expense.Edit(request.Date, request.Name, request.Supplier, named ?? request.CategoryId ?? expense.CategoryId, Checks.Cents(request.Amount),
            request.Currency, request.IsConstruction, request.Method, request.PaidBy, request.Note);
        await _expenses.SaveChangesAsync(cancellationToken);
        return ToResponse(expense);
    }

    public async Task<ChangeSummary> ChangeManyAsync(
        Guid projectId, ChangeExpensesRequest request, CancellationToken cancellationToken = default)
    {
        CheckRows(request.Ids.Count);
        Checks.Date(request.Date);
        var name = request.Name is null ? null : Checks.Name(request.Name, Expense.MaxNameLength);
        Checks.Length(request.Supplier, Expense.MaxSupplierLength);
        if (request.CategoryId is { } categoryId && !(await CategoryIdsAsync(projectId, cancellationToken)).Contains(categoryId))
        {
            throw MissingCategory();
        }

        var expenses = await _expenses.FindAsync(projectId, request.Ids, cancellationToken);
        foreach (var expense in expenses)
        {
            expense.Edit(request.Date ?? expense.Date, name ?? expense.Name, request.Supplier ?? expense.Supplier,
                request.CategoryId ?? expense.CategoryId, expense.Amount, expense.Currency, request.IsConstruction ?? expense.IsConstruction,
                expense.Method, expense.PaidBy, expense.Note);
        }

        await _expenses.SaveChangesAsync(cancellationToken);
        return new ChangeSummary { Count = expenses.Count };
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var expense = await FindAsync(id, cancellationToken);
        expense.Delete();
        await _expenses.SaveChangesAsync(cancellationToken);
    }

    public async Task<ChangeSummary> DeleteManyAsync(Guid projectId, ExpenseIdsRequest request, CancellationToken cancellationToken = default)
    {
        CheckRows(request.Ids.Count);
        var expenses = await _expenses.FindAsync(projectId, request.Ids, cancellationToken);
        foreach (var expense in expenses)
        {
            expense.Delete();
        }

        await _expenses.SaveChangesAsync(cancellationToken);
        return new ChangeSummary { Count = expenses.Count };
    }

    internal static ExpenseResponse ToResponse(Expense expense)
    {
        return new ExpenseResponse
        {
            Id = expense.Id,
            Date = expense.Date,
            Name = expense.Name,
            Supplier = expense.Supplier,
            CategoryId = expense.CategoryId,
            Amount = expense.Amount,
            Currency = expense.Currency,
            IsConstruction = expense.IsConstruction,
            Method = expense.Method,
            PaidBy = expense.PaidBy,
            Note = expense.Note,
            Source = expense.Source,
            UpdatedAt = expense.UpdatedAt,
            UpdatedBy = expense.UpdatedBy,
        };
    }

    private static void Validate(ExpenseRequest request, IReadOnlySet<Guid> categories, bool mayHaveNoAmount)
    {
        Checks.Name(request.Name, Expense.MaxNameLength);
        if (request.Amount != 0 || !mayHaveNoAmount)
        {
            Checks.Amount(request.Amount);
        }

        Checks.Date(request.Date);
        Checks.Length(request.Supplier, Expense.MaxSupplierLength);
        Checks.Length(request.PaidBy, Expense.MaxPaidByLength);
        Checks.Length(request.Note, Expense.MaxNoteLength);
        Checks.Known(request.Currency);
        Checks.Known(request.Method);
        if (request.CategoryId is { } categoryId && !categories.Contains(categoryId))
        {
            throw MissingCategory();
        }
    }

    private static void CheckRows(int count)
    {
        if (count == 0)
        {
            throw new InvalidRequestException(ErrorCode.NothingSelected, "Nothing is selected.");
        }

        if (count > MaxRows)
        {
            throw new InvalidRequestException(ErrorCode.TooManyRows, $"At most {MaxRows} rows can be changed at once.");
        }
    }

    private static InvalidRequestException MissingCategory()
    {
        return new InvalidRequestException(ErrorCode.CategoryMissing, "The category does not exist.");
    }

    private async Task<ExpenseResponse> AddOneAsync(Guid projectId, ExpenseRequest request, Guid? id, CancellationToken cancellationToken)
    {
        await _projects.GetAsync(projectId, cancellationToken);
        var expense = (await CreateAsync(projectId, [request], cancellationToken, id))[0];
        _expenses.Add(expense);
        await _expenses.SaveChangesAsync(cancellationToken);
        return ToResponse(expense);
    }

    private async Task<MoneyTotal> OfKindAsync(
        Guid projectId, ExpenseQuery query, bool isConstruction, UsdRates rates, CancellationToken cancellationToken)
    {
        return query.IsConstruction is { } asked && asked != isConstruction
            ? MoneyTotals.Of([], rates)
            : MoneyTotals.Of(await _expenses.GetTotalsAsync(projectId, query with { IsConstruction = isConstruction }, cancellationToken), rates);
    }

    private async Task<IReadOnlyList<Expense>> CreateAsync(
        Guid projectId, IReadOnlyList<ExpenseRequest> requests, CancellationToken cancellationToken, Guid? onlyId = null)
    {
        var categories = await _categories.GetAllAsync(projectId, cancellationToken);
        var categoryIds = categories.Select(c => c.Id).ToHashSet();
        foreach (var request in requests)
        {
            Validate(request, categoryIds, mayHaveNoAmount: false);
        }

        var finder = new CategoryFinder(await _expenses.GetNamesAsync(projectId, cancellationToken));
        var known = categories.ToList();
        var ids = new RecordIdSequence(_timeProvider.GetUtcNow(), requests.Count);
        return requests
            .Select(r => new Expense(onlyId ?? ids.Next(), projectId, r.Date, r.Name, r.Supplier,
                Named(projectId, r, known) ?? r.CategoryId ?? finder.For(r.Name) ?? Fallback(projectId, known),
                Checks.Cents(r.Amount), r.Currency, r.IsConstruction, r.Method, r.PaidBy, r.Note))
            .ToList();
    }

    /// <summary>The category a typed name stands for: the project's one of that name, else a new one, added to the list.</summary>
    private Guid? Named(Guid projectId, ExpenseRequest request, List<ExpenseCategory> known)
    {
        if (string.IsNullOrWhiteSpace(request.CategoryName))
        {
            return null;
        }

        var name = Checks.Name(request.CategoryName, ExpenseCategory.MaxNameLength);
        return Find(known, name)?.Id ?? Make(projectId, name, null, known).Id;
    }

    /// <summary>სხვა, made the first time an expense needs it.</summary>
    private Guid Fallback(Guid projectId, List<ExpenseCategory> known)
    {
        return (known.FirstOrDefault(c => c.Key == DefaultCategories.Other) ?? Find(known, OtherName)
            ?? Make(projectId, OtherName, DefaultCategories.Other, known)).Id;
    }

    private static ExpenseCategory? Find(IReadOnlyList<ExpenseCategory> known, string name)
    {
        return known.FirstOrDefault(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));
    }

    private ExpenseCategory Make(Guid projectId, string name, string? key, List<ExpenseCategory> known)
    {
        var position = known.Select(c => c.Position).DefaultIfEmpty().Max() + 1;
        var color = key == DefaultCategories.Other ? "gray" : Colors[known.Count % Colors.Length];
        var category = new ExpenseCategory(Guid.CreateVersion7(), projectId, position, name, color, CategoryKind.Cost, key);
        _categories.Add(category);
        known.Add(category);
        return category;
    }

    private async Task<Expense> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _expenses.FindAsync(id, cancellationToken) ?? throw new RecordNotFoundException($"Expense {id} does not exist.");
    }

    private async Task<IReadOnlySet<Guid>> CategoryIdsAsync(Guid projectId, CancellationToken cancellationToken)
    {
        return (await _categories.GetAllAsync(projectId, cancellationToken)).Select(c => c.Id).ToHashSet();
    }
}
