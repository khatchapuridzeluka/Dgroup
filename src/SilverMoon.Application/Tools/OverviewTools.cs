using System.ComponentModel;
using System.Text;
using SilverMoon.Application.Interfaces.Services;

namespace SilverMoon.Application.Tools;

public class OverviewTools
{
    private readonly IDashboardService _dashboard;
    private readonly IFundingService _funding;
    private readonly IBudgetService _budget;
    private readonly ChatContext _context;

    public OverviewTools(IDashboardService dashboard, IFundingService funding, IBudgetService budget, ChatContext context)
    {
        _dashboard = dashboard;
        _funding = funding;
        _budget = budget;
        _context = context;
    }

    [AgentTool("get_overview")]
    [Description(
        "The whole project in one view: sales and what is still owed, everything spent, the units by type, what each partner, "
        + "bank and lender put in and got back, the budget, and the expected profit if everything free were sold at its list "
        + "price. Use it for general questions and for partners, the bank, the budget and the profit.")]
    public async Task<string> GetOverviewAsync(CancellationToken cancellationToken)
    {
        if (!_context.TryCall("get_overview"))
        {
            return ToolText.TooManyCalls;
        }

        var projectId = _context.ProjectId;
        var dashboard = await _dashboard.GetAsync(projectId, cancellationToken);
        var funding = await _funding.GetAsync(projectId, cancellationToken);
        var budget = await _budget.GetAsync(projectId, cancellationToken);
        var profit = await _funding.GetProfitAsync(projectId, null, cancellationToken);
        var sales = dashboard.Sales;

        var text = new StringBuilder();
        text.AppendLine($"Sales: {sales.Sales} sold for {ToolText.Usd(sales.Price)}, received {ToolText.Usd(sales.Paid)} ({sales.PaidPercent}%), "
            + $"still owed {ToolText.Usd(sales.Remaining)}.");
        text.AppendLine($"Spent: {dashboard.Spent.Count} expenses, {ToolText.Total(dashboard.Spent)}.");
        text.AppendLine($"Of that, costs without interest and money returned to partners and lenders: {ToolText.Total(dashboard.Costs)}.");
        foreach (var units in dashboard.Units)
        {
            text.AppendLine($"{units.Type}: {units.Count} units, {units.Sold} sold, {units.Free} free worth {ToolText.Usd(units.FreeValue)}.");
        }

        text.AppendLine($"Partners, bank and lenders (dollars): put in {ToolText.Usd(funding.Contributed)}, got back {ToolText.Usd(funding.Returned)}, "
            + $"balance {ToolText.Usd(funding.Balance)}, interest {ToolText.Usd(funding.Interest)}.");
        foreach (var source in funding.Sources)
        {
            text.AppendLine($"- {source.Name} ({source.Kind}{(source.SharePercent is { } share ? $", {ToolText.Number(share)}% share" : "")}): "
                + $"put in {ToolText.Usd(source.Contributed)}, got back {ToolText.Usd(source.Returned)}, balance {ToolText.Usd(source.Balance)}, "
                + $"interest {ToolText.Usd(source.Interest)}");
        }

        text.AppendLine($"Budget (dollars): planned {ToolText.Usd(budget.Planned)}, spent on it {ToolText.Usd(budget.Spent)}, "
            + $"still to spend {ToolText.Usd(budget.Remaining)}; {budget.Items.Count} items.");
        text.AppendLine($"Expected profit (dollars): sales {ToolText.Usd(profit.Sales)} plus free units {ToolText.Usd(profit.Free)} = income "
            + $"{ToolText.Usd(profit.Income)}; minus costs {ToolText.Usd(profit.Costs)} and interest {ToolText.Usd(profit.Interest)} = "
            + $"{ToolText.Usd(profit.Profit)}. Counting the whole budget instead of what is spent: {ToolText.Usd(profit.PlannedProfit)}.");

        _context.Link("overview");
        _context.Link("partners");
        return text.ToString();
    }
}
