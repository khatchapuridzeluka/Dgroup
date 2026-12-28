using System.ComponentModel;
using System.Text;
using BuildMore.Application.Interfaces.Services;

namespace BuildMore.Application.Tools;

public class OverviewTools
{
    private readonly IDashboardService _dashboard;
    private readonly ChatContext _context;

    public OverviewTools(IDashboardService dashboard, ChatContext context)
    {
        _dashboard = dashboard;
        _context = context;
    }

    [AgentTool("get_overview")]
    [Description(
        "The whole project in one view: sales and what is still owed, everything spent, and the units by type with what the free "
        + "ones are worth at their list prices. Use it for general questions.")]
    public async Task<string> GetOverviewAsync(CancellationToken cancellationToken)
    {
        if (!_context.TryCall("get_overview"))
        {
            return ToolText.TooManyCalls;
        }

        var projectId = _context.ProjectId;
        var dashboard = await _dashboard.GetAsync(projectId, cancellationToken);
        var sales = dashboard.Sales;

        var text = new StringBuilder();
        text.AppendLine($"Sales: {sales.Sales} sold for {ToolText.Usd(sales.Price)}, received {ToolText.Usd(sales.Paid)} ({sales.PaidPercent}%), "
            + $"still owed {ToolText.Usd(sales.Remaining)}.");
        text.AppendLine($"Spent: {dashboard.Spent.Count} expenses, {ToolText.Total(dashboard.Spent)}.");
        text.AppendLine($"Of that, costs of the building, without interest and money returned to partners: {ToolText.Total(dashboard.Costs)}.");
        foreach (var units in dashboard.Units)
        {
            text.AppendLine($"{units.Type}: {units.Count} units, {units.Sold} sold, {units.Free} free worth {ToolText.Usd(units.FreeValue)}.");
        }

        _context.Link("overview");
        return text.ToString();
    }
}
