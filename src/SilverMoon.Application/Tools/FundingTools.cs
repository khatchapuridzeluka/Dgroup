using System.ComponentModel;
using System.Globalization;
using System.Text;
using SilverMoon.Application.Contracts;
using SilverMoon.Application.Interfaces.Services;
using SilverMoon.Domain.Funding;

namespace SilverMoon.Application.Tools;

public class FundingTools
{
    private const int MaxEntries = 40;

    private readonly IFundingService _funding;
    private readonly ChatContext _context;

    public FundingTools(IFundingService funding, ChatContext context)
    {
        _funding = funding;
        _context = context;
    }

    [AgentTool("query_funding")]
    [Description(
        "The partners, the bank and lenders in detail, the same as the Partners page: each with its share, interest rate, what it "
        + "put in, got back, its balance and the interest paid, and its share of the expected profit. For one source it also lists "
        + "every contribution and return with its date and note, and the interest by year. Money is in dollars.")]
    public async Task<string> QueryFundingAsync(
        [Description("A partner's, bank's or lender's name or part of it; leave out for all of them")] string? source,
        CancellationToken cancellationToken)
    {
        if (!_context.TryCall("query_funding"))
        {
            return ToolText.TooManyCalls;
        }

        var funding = await _funding.GetAsync(_context.ProjectId, cancellationToken);
        var profit = await _funding.GetProfitAsync(_context.ProjectId, null, cancellationToken);
        var sources = funding.Sources
            .Where(s => string.IsNullOrWhiteSpace(source) || s.Name.Contains(source.Trim(), StringComparison.CurrentCultureIgnoreCase))
            .ToList();
        if (sources.Count == 0)
        {
            return $"Not run: no partner, bank or lender matches '{source}'. They are: {string.Join(", ", funding.Sources.Select(s => s.Name))}.";
        }

        var text = new StringBuilder();
        text.AppendLine($"All of them: put in {ToolText.Usd(funding.Contributed)}, got back {ToolText.Usd(funding.Returned)}, "
            + $"balance {ToolText.Usd(funding.Balance)}, interest {ToolText.Usd(funding.Interest)}.");
        foreach (var item in sources)
        {
            var share = profit.Shares.FirstOrDefault(s => s.SourceId == item.Id);
            text.AppendLine($"{item.Name} ({item.Kind}"
                + (item.SharePercent is { } percent ? $", {ToolText.Number(percent)}% share" : "")
                + (item.InterestRate is { } rate ? $", interest rate {ToolText.Number(rate)}%" : "")
                + $"): put in {ToolText.Usd(item.Contributed)}, got back {ToolText.Usd(item.Returned)}, balance {ToolText.Usd(item.Balance)}, "
                + $"interest {ToolText.Usd(item.Interest)}"
                + (share is null ? "" : $"; share of the expected profit {ToolText.Usd(share.Amount)}, counting the whole budget {ToolText.Usd(share.PlannedAmount)}")
                + (string.IsNullOrWhiteSpace(item.Note) ? "" : $". Note: {item.Note}"));
            if (sources.Count == 1)
            {
                Entries(text, item);
            }
        }

        _context.Link("partners");
        return text.ToString();
    }

    private static void Entries(StringBuilder text, FundingSourceResponse source)
    {
        foreach (var type in new[] { FundingEntryType.Contribution, FundingEntryType.Return })
        {
            var entries = source.Entries.Where(e => e.Type == type).OrderBy(e => e.Date ?? DateOnly.MaxValue).ToList();
            text.AppendLine($"{(type == FundingEntryType.Contribution ? "Contributions" : "Returns")}: {entries.Count}, "
                + $"{entries.Count(e => e.Date is null)} without a date.");
            foreach (var entry in entries.Take(MaxEntries))
            {
                text.AppendLine($"   - {ToolText.Money(entry.Amount, entry.Currency)} on {ToolText.Date(entry.Date)}"
                    + (string.IsNullOrWhiteSpace(entry.Note) ? "" : $", {entry.Note}"));
            }

            if (entries.Count > MaxEntries)
            {
                text.AppendLine($"   and {entries.Count - MaxEntries} more.");
            }
        }

        var interest = source.Entries.Where(e => e.Type == FundingEntryType.Interest).ToList();
        if (interest.Count > 0)
        {
            text.AppendLine("Interest paid by year:");
            foreach (var year in interest.GroupBy(e => e.Date?.Year).OrderBy(g => g.Key ?? int.MaxValue))
            {
                text.AppendLine($"   - {year.Key?.ToString(CultureInfo.InvariantCulture) ?? "no date"}: {year.Count()} payments, "
                    + string.Join(" and ", year.GroupBy(e => e.Currency).Select(c => ToolText.Money(c.Sum(e => e.Amount), c.Key))));
            }
        }
    }
}
