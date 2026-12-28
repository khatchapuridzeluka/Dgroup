using SilverMoon.Application.Contracts;
using SilverMoon.Application.Exceptions;
using SilverMoon.Application.Interfaces;
using SilverMoon.Application.Interfaces.Services;
using SilverMoon.Domain.Common;
using SilverMoon.Domain.Expenses;
using SilverMoon.Domain.Funding;
using SilverMoon.Domain.Sales;

namespace SilverMoon.Application.Services;

public class FundingService : IFundingService
{
    private readonly IFundingStore _funding;
    private readonly IProjectStore _projects;
    private readonly IUnitStore _units;
    private readonly IDealStore _deals;
    private readonly IExpenseStore _expenses;
    private readonly IExpenseCategoryStore _categories;
    private readonly IBudgetStore _budget;
    private readonly IExchangeRateStore _rates;

    public FundingService(
        IFundingStore funding, IProjectStore projects, IUnitStore units, IDealStore deals, IExpenseStore expenses,
        IExpenseCategoryStore categories, IBudgetStore budget, IExchangeRateStore rates)
    {
        _funding = funding;
        _projects = projects;
        _units = units;
        _deals = deals;
        _expenses = expenses;
        _categories = categories;
        _budget = budget;
        _rates = rates;
    }

    public async Task<FundingOverviewResponse> GetAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var project = await _projects.GetAsync(projectId, cancellationToken);
        var rates = await _rates.ForAsync(project, cancellationToken);
        var sources = (await _funding.GetAllAsync(projectId, cancellationToken)).Select(s => ToResponse(s, rates)).ToList();
        return new FundingOverviewResponse
        {
            Sources = sources,
            Contributed = sources.Sum(s => s.Contributed),
            Returned = sources.Sum(s => s.Returned),
            Balance = sources.Sum(s => s.Balance),
            Interest = sources.Sum(s => s.Interest),
        };
    }

    public async Task<FundingSourceResponse> AddAsync(
        Guid projectId, FundingSourceRequest request, CancellationToken cancellationToken = default)
    {
        Validate(request);
        var project = await _projects.GetAsync(projectId, cancellationToken);
        var rates = await _rates.ForAsync(project, cancellationToken);
        var position = await _funding.GetLastPositionAsync(projectId, cancellationToken) + 1;
        var source = new FundingSource(Guid.CreateVersion7(), projectId, position, request.Name, request.Kind, request.SharePercent,
            request.InterestRate, request.Note);
        _funding.Add(source);
        await _funding.SaveChangesAsync(cancellationToken);
        return ToResponse(source, rates);
    }

    public async Task<FundingSourceResponse> UpdateAsync(Guid id, FundingSourceRequest request, CancellationToken cancellationToken = default)
    {
        Validate(request);
        var source = await FindAsync(id, cancellationToken);
        source.Edit(request.Name, request.Kind, request.SharePercent, request.InterestRate, request.Note);
        await _funding.SaveChangesAsync(cancellationToken);
        return await ToResponseAsync(source, cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var source = await FindAsync(id, cancellationToken);
        source.Delete();
        await _funding.SaveChangesAsync(cancellationToken);
    }

    public async Task<FundingSourceResponse> AddEntryAsync(
        Guid sourceId, FundingEntryRequest request, CancellationToken cancellationToken = default)
    {
        Validate(request);
        var source = await FindAsync(sourceId, cancellationToken);
        _funding.Add(new FundingEntry(Guid.CreateVersion7(), source.ProjectId, sourceId, request.Type, Checks.Cents(request.Amount),
            request.Currency, request.Date, request.Note));
        await _funding.SaveChangesAsync(cancellationToken);
        return await ToResponseAsync(source, cancellationToken);
    }

    public async Task<FundingSourceResponse> UpdateEntryAsync(
        Guid entryId, FundingEntryRequest request, CancellationToken cancellationToken = default)
    {
        Validate(request);
        var entry = await FindEntryAsync(entryId, cancellationToken);
        entry.Edit(request.Type, Checks.Cents(request.Amount), request.Currency, request.Date, request.Note);
        await _funding.SaveChangesAsync(cancellationToken);
        return await ToResponseAsync(await FindAsync(entry.SourceId, cancellationToken), cancellationToken);
    }

    public async Task DeleteEntryAsync(Guid entryId, CancellationToken cancellationToken = default)
    {
        var entry = await FindEntryAsync(entryId, cancellationToken);
        entry.Delete();
        await _funding.SaveChangesAsync(cancellationToken);
    }

    public async Task<ProfitResponse> GetProfitAsync(Guid projectId, decimal? pricePerM2, CancellationToken cancellationToken = default)
    {
        var project = await _projects.GetAsync(projectId, cancellationToken);
        var rates = await _rates.ForAsync(project, cancellationToken);
        var deals = await _deals.GetAllAsync(projectId, cancellationToken);
        var units = UnitFigures.List(await _units.GetAllAsync(projectId, cancellationToken), deals);
        var free = units.Where(u => u.Status == UnitStatus.Free).ToList();
        var freeWithArea = free.Where(u => u.Area is > 0).ToList();
        var freeArea = freeWithArea.Sum(u => u.Area!.Value);
        var withoutArea = free.Where(u => u.Area is not > 0).Sum(u => u.Price ?? 0);
        var chosen = Checks.Price(pricePerM2);
        var areaValue = chosen is > 0 ? Checks.Cents(freeArea * chosen.Value) : freeWithArea.Sum(u => u.Price ?? 0);

        var sales = deals.Where(d => d.Kind == DealKind.Sale).Sum(d => d.Price);
        var income = sales + areaValue + withoutArea;
        var costs = await CostsAsync(projectId, rates, cancellationToken);
        var sources = await _funding.GetAllAsync(projectId, cancellationToken);
        var interest = sources.Sum(s => s.Total(FundingEntryType.Interest, rates));
        var planned = (await _budget.GetAllAsync(projectId, cancellationToken)).Sum(b => Money.InUsd(b.Amount, b.Currency, rates.Latest));
        var profit = income - costs - interest;
        var plannedProfit = income - planned;

        return new ProfitResponse
        {
            Sales = sales,
            Free = areaValue + withoutArea,
            FreeArea = freeArea,
            FreePerM2 = UnitFigures.PerM2(areaValue, freeArea),
            Income = income,
            Costs = costs,
            Interest = interest,
            Profit = profit,
            Planned = planned,
            PlannedProfit = plannedProfit,
            Shares = sources
                .Where(s => s.Kind == FundingKind.Partner && s.SharePercent is > 0)
                .Select(s => new ProfitShare
                {
                    SourceId = s.Id,
                    Name = s.Name,
                    Percent = s.SharePercent!.Value,
                    Amount = Checks.Cents(profit * s.SharePercent.Value / 100),
                    PlannedAmount = Checks.Cents(plannedProfit * s.SharePercent.Value / 100),
                })
                .ToList(),
        };
    }

    private static FundingSourceResponse ToResponse(FundingSource source, UsdRates rates)
    {
        var contributed = source.Total(FundingEntryType.Contribution, rates);
        var returned = source.Total(FundingEntryType.Return, rates);
        var active = source.Entries.Where(e => !e.IsDeleted).ToList();
        var ordered = active.Any(e => e.Date is null) ? active.OrderBy(e => e.Id) : active.OrderBy(e => e.Date).ThenBy(e => e.Id);

        return new FundingSourceResponse
        {
            Id = source.Id,
            Name = source.Name,
            Kind = source.Kind,
            SharePercent = source.SharePercent,
            InterestRate = source.InterestRate,
            Note = source.Note,
            Contributed = contributed,
            Returned = returned,
            Balance = contributed - returned,
            Interest = source.Total(FundingEntryType.Interest, rates),
            Entries = ordered
                .Select(e => new FundingEntryResponse
                {
                    Id = e.Id,
                    Type = e.Type,
                    Amount = e.Amount,
                    Currency = e.Currency,
                    Date = e.Date,
                    Note = e.Note,
                    ImportedFrom = e.ImportedFrom,
                })
                .ToList(),
        };
    }

    private static void Validate(FundingSourceRequest request)
    {
        Checks.Name(request.Name, FundingSource.MaxNameLength);
        Checks.Known(request.Kind);
        Checks.Percent(request.SharePercent);
        Checks.Percent(request.InterestRate);
        Checks.Length(request.Note, FundingSource.MaxNoteLength);
    }

    private static void Validate(FundingEntryRequest request)
    {
        Checks.Known(request.Type);
        Checks.PositiveAmount(request.Amount);
        Checks.Known(request.Currency);
        Checks.Date(request.Date);
        Checks.Length(request.Note, FundingEntry.MaxNoteLength);
    }

    private async Task<decimal> CostsAsync(Guid projectId, UsdRates rates, CancellationToken cancellationToken)
    {
        var financing = (await _categories.GetAllAsync(projectId, cancellationToken))
            .Where(c => c.Kind == CategoryKind.Financing)
            .Select(c => c.Id)
            .ToHashSet();
        var totals = await _expenses.GetCategoryTotalsAsync(projectId, new ExpenseQuery(), cancellationToken);
        return MoneyTotals.Of(totals.Where(t => !financing.Contains(t.CategoryId!.Value)), rates).AllInUsd;
    }

    private async Task<FundingSource> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _funding.FindAsync(id, cancellationToken) ?? throw new RecordNotFoundException($"Funding source {id} does not exist.");
    }

    private async Task<FundingEntry> FindEntryAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _funding.FindEntryAsync(id, cancellationToken) ?? throw new RecordNotFoundException($"Funding entry {id} does not exist.");
    }

    private async Task<FundingSourceResponse> ToResponseAsync(FundingSource source, CancellationToken cancellationToken)
    {
        var project = await _projects.GetAsync(source.ProjectId, cancellationToken);
        var rates = await _rates.ForAsync(project, cancellationToken);
        return ToResponse(source, rates);
    }
}
