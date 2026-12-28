using SilverMoon.Application.Contracts;
using SilverMoon.Application.Exceptions;
using SilverMoon.Application.Interfaces;
using SilverMoon.Application.Interfaces.Services;
using SilverMoon.Application.Models;
using SilverMoon.Domain.Budget;
using SilverMoon.Domain.Common;

namespace SilverMoon.Application.Services;

public class BudgetService : IBudgetService
{
    private readonly IBudgetStore _budget;
    private readonly IExpenseStore _expenses;
    private readonly IProjectStore _projects;
    private readonly IExchangeRateStore _rates;

    public BudgetService(IBudgetStore budget, IExpenseStore expenses, IProjectStore projects, IExchangeRateStore rates)
    {
        _budget = budget;
        _expenses = expenses;
        _projects = projects;
        _rates = rates;
    }

    public async Task<BudgetResponse> GetAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var project = await _projects.GetAsync(projectId, cancellationToken);
        var rates = await _rates.ForAsync(project, cancellationToken);
        var names = await _expenses.GetNameTotalsAsync(projectId, new ExpenseQuery(), cancellationToken);
        var budget = await _budget.GetAllAsync(projectId, cancellationToken);
        var items = budget.Select(i => ToResponse(i, names, rates)).ToList();
        return new BudgetResponse
        {
            Items = items,
            Planned = items.Sum(i => Money.InUsd(i.Amount, i.Currency, rates.Latest)),
            Spent = budget.Sum(i => MoneyTotals.Of(Matching(i, names), rates).AllInUsd),
            Remaining = items.Sum(i => Money.InUsd(i.Remaining, i.Currency, rates.Latest)),
            UsdRate = rates.Latest,
        };
    }

    public async Task<BudgetItemResponse> AddAsync(Guid projectId, BudgetItemRequest request, CancellationToken cancellationToken = default)
    {
        Validate(request);
        await _projects.GetAsync(projectId, cancellationToken);
        var position = await _budget.GetLastPositionAsync(projectId, cancellationToken) + 1;
        var item = new BudgetItem(Guid.CreateVersion7(), projectId, position, request.Name, Checks.Cents(request.Amount), request.Currency,
            request.Status, request.Match, request.Note);
        _budget.Add(item);
        await _budget.SaveChangesAsync(cancellationToken);
        return await ToResponseAsync(item, cancellationToken);
    }

    public async Task<BudgetItemResponse> UpdateAsync(Guid id, BudgetItemRequest request, CancellationToken cancellationToken = default)
    {
        Validate(request);
        var item = await FindAsync(id, cancellationToken);
        item.Edit(request.Name, Checks.Cents(request.Amount), request.Currency, request.Status, request.Match, request.Note);
        await _budget.SaveChangesAsync(cancellationToken);
        return await ToResponseAsync(item, cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var item = await FindAsync(id, cancellationToken);
        item.Delete();
        await _budget.SaveChangesAsync(cancellationToken);
    }

    private static BudgetItemResponse ToResponse(BudgetItem item, IReadOnlyList<ExpenseTotal> names, UsdRates rates)
    {
        var words = item.MatchWords();
        var matching = Matching(item, names);
        decimal? spent = words.Count == 0 ? null : In(item.Currency, MoneyTotals.Of(matching, rates));

        return new BudgetItemResponse
        {
            Id = item.Id,
            Name = item.Name,
            Amount = item.Amount,
            Currency = item.Currency,
            Status = item.Status,
            Match = item.Match,
            Note = item.Note,
            Spent = spent,
            SpentCount = words.Count == 0 ? null : matching.Sum(n => n.Count),
            Remaining = item.Status == BudgetStatus.Done ? 0 : Math.Max(0, item.Amount - (spent ?? 0)),
        };
    }

    private static IReadOnlyList<ExpenseTotal> Matching(BudgetItem item, IReadOnlyList<ExpenseTotal> names)
    {
        var words = item.MatchWords();
        return names.Where(n => words.Any(w => Contains(n.Name, w) || Contains(n.Supplier, w))).ToList();
    }

    private static decimal In(Currency currency, MoneyTotal total)
    {
        return currency == Currency.USD ? total.AllInUsd : total.AllInGel;
    }

    private static bool Contains(string? text, string word)
    {
        return text is not null && text.Contains(word, StringComparison.OrdinalIgnoreCase);
    }

    private static void Validate(BudgetItemRequest request)
    {
        Checks.Name(request.Name, BudgetItem.MaxNameLength);
        Checks.PositiveAmount(request.Amount);
        Checks.Known(request.Currency);
        Checks.Known(request.Status);
        Checks.Length(request.Match, BudgetItem.MaxMatchLength);
        Checks.Length(request.Note, BudgetItem.MaxNoteLength);
    }

    private async Task<BudgetItem> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _budget.FindAsync(id, cancellationToken) ?? throw new RecordNotFoundException($"Budget item {id} does not exist.");
    }

    private async Task<BudgetItemResponse> ToResponseAsync(BudgetItem item, CancellationToken cancellationToken)
    {
        var project = await _projects.GetAsync(item.ProjectId, cancellationToken);
        var rates = await _rates.ForAsync(project, cancellationToken);
        return ToResponse(item, await _expenses.GetNameTotalsAsync(item.ProjectId, new ExpenseQuery(), cancellationToken), rates);
    }
}
