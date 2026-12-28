using System.ComponentModel;
using System.Globalization;
using System.Text;
using SilverMoon.Application.Interfaces.Services;

namespace SilverMoon.Application.Tools;

public class CashFlowTools
{
    private readonly IDashboardService _dashboard;
    private readonly IFundingService _funding;
    private readonly ChatContext _context;

    public CashFlowTools(IDashboardService dashboard, IFundingService funding, ChatContext context)
    {
        _dashboard = dashboard;
        _funding = funding;
        _context = context;
    }

    [AgentTool("query_cash_flow")]
    [Description(
        "Money in and out month by month, the same as the chart on the Overview page: what buyers paid, what was spent, the "
        + "difference and the running balance, every month in order with its rank, and the totals of the period. Use it for "
        + "questions about a month or a period: how much came in, whether more came in than went out, the best or worst month. "
        + "Payments without a date are in no month, and partners' and the bank's money has no dates, so neither is in the months; "
        + "the tool says how much they are. Money is in dollars; lari expenses are converted at the rate of each day.")]
    public async Task<string> QueryCashFlowAsync(
        [Description("First day, yyyy-MM-dd; leave out for the project's start")] string? from,
        [Description("Last day, yyyy-MM-dd; leave out for today")] string? to,
        CancellationToken cancellationToken)
    {
        if (!_context.TryCall("query_cash_flow"))
        {
            return ToolText.TooManyCalls;
        }

        if (!ToolText.TryDate(from, out var fromDate) || !ToolText.TryDate(to, out var toDate))
        {
            return "Not run: write the dates as yyyy-MM-dd.";
        }

        var dashboard = await _dashboard.GetAsync(_context.ProjectId, cancellationToken);
        var funding = await _funding.GetAsync(_context.ProjectId, cancellationToken);
        var firstMonth = fromDate is { } f ? new DateOnly(f.Year, f.Month, 1) : DateOnly.MinValue;
        var months = dashboard.Months.Where(m => m.Month >= firstMonth && (toDate is null || m.Month <= toDate)).ToList();
        var text = new StringBuilder();
        if (months.Count == 0)
        {
            return "No money came in or went out in that period.";
        }

        var rows = months.Select(m => (m.Month, In: m.Received, Out: m.Spent.AllInUsd, Net: m.Received - m.Spent.AllInUsd)).ToList();
        var ranks = rows.OrderByDescending(r => r.Net).Select((r, i) => (r.Month, Rank: i + 1)).ToDictionary(r => r.Month, r => r.Rank);
        var received = rows.Sum(r => r.In);
        var spent = rows.Sum(r => r.Out);
        text.AppendLine($"From {months[0].Month:MM.yyyy} to {months[^1].Month:MM.yyyy}, {months.Count} months: buyers paid {ToolText.Usd(received)}, "
            + $"spent {ToolText.Usd(Math.Round(spent, 2))}, difference {ToolText.Usd(Math.Round(received - spent, 2))}. "
            + $"On average per month: in {ToolText.Usd(Math.Round(received / months.Count, 2))}, out {ToolText.Usd(Math.Round(spent / months.Count, 2))}.");
        text.AppendLine($"Months with more in than out: {rows.Count(r => r.Net > 0)}; with more out than in: {rows.Count(r => r.Net < 0)}.");
        text.AppendLine("Every month in order (rank 1 = the best difference); in, out, difference, running balance of the period:");
        var running = 0m;
        foreach (var row in rows)
        {
            running += row.Net;
            var spentText = months.First(m => m.Month == row.Month).Spent;
            text.AppendLine($"#{ranks[row.Month]} {row.Month.ToString("MM.yyyy", CultureInfo.InvariantCulture)}: in {ToolText.Usd(row.In)}, "
                + $"out {ToolText.Usd(Math.Round(row.Out, 2))} ({ToolText.Total(spentText)}), difference {ToolText.Usd(Math.Round(row.Net, 2))}, "
                + $"balance {ToolText.Usd(Math.Round(running, 2))}");
        }

        text.AppendLine($"Not in any month: buyers' payments without a date, {ToolText.Usd(dashboard.Sales.Paid - dashboard.Months.Sum(m => m.Received))} "
            + $"in all; partners, the bank and lenders put in {ToolText.Usd(funding.Contributed)} in all, without dates.");
        _context.Link("overview");
        return text.ToString();
    }
}
