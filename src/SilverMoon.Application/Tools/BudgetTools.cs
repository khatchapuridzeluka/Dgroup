using System.ComponentModel;
using System.Text;
using SilverMoon.Application.Interfaces.Services;
using SilverMoon.Domain.Budget;
using SilverMoon.Domain.Common;

namespace SilverMoon.Application.Tools;

public class BudgetTools
{
    private readonly IBudgetService _budget;
    private readonly ChatContext _context;

    public BudgetTools(IBudgetService budget, ChatContext context)
    {
        _budget = budget;
        _context = context;
    }

    [AgentTool("query_budget")]
    [Description(
        "The budget line by line, the same as the Budget page: each item's planned amount, what the expenses matching its words "
        + "add up to, what is still to spend and whether it is already over, ranked. The totals are in dollars; each item is in "
        + "its own currency. Spending is found by the item's search words, so an item without words shows no spending.")]
    public async Task<string> QueryBudgetAsync(
        [Description("An item's name or part of it")] string? item,
        [Description("planned, inProgress or done; leave out for all")] string? status,
        [Description("remaining, planned, spent or over (the most over the plan first); remaining when left out")] string? sortBy,
        CancellationToken cancellationToken)
    {
        if (!_context.TryCall("query_budget"))
        {
            return ToolText.TooManyCalls;
        }

        BudgetStatus? wanted = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<BudgetStatus>(status.Trim(), true, out var parsed))
            {
                return "Not run: status must be planned, inProgress or done.";
            }

            wanted = parsed;
        }

        var budget = await _budget.GetAsync(_context.ProjectId, cancellationToken);
        var items = budget.Items
            .Where(i => string.IsNullOrWhiteSpace(item) || i.Name.Contains(item.Trim(), StringComparison.CurrentCultureIgnoreCase))
            .Where(i => wanted is null || i.Status == wanted)
            .Select(i => (Item: i, Over: Math.Max(0, (i.Spent ?? 0) - i.Amount)))
            .ToList();
        decimal Usd(decimal amount, Currency currency) => currency == Currency.USD ? amount : amount / budget.UsdRate;
        var sorted = (sortBy ?? "remaining").Trim().ToLowerInvariant() switch
        {
            "planned" => items.OrderByDescending(i => Usd(i.Item.Amount, i.Item.Currency)),
            "spent" => items.OrderByDescending(i => Usd(i.Item.Spent ?? 0, i.Item.Currency)),
            "over" => items.OrderByDescending(i => Usd(i.Over, i.Item.Currency)),
            _ => items.OrderByDescending(i => Usd(i.Item.Remaining, i.Item.Currency)),
        };
        var text = new StringBuilder();
        text.AppendLine($"The whole budget (dollars): planned {ToolText.Usd(budget.Planned)}, spent on it {ToolText.Usd(budget.Spent)}, "
            + $"still to spend {ToolText.Usd(budget.Remaining)}; {budget.Items.Count} items, {budget.Items.Count(i => i.Amount < (i.Spent ?? 0))} over the plan.");
        text.AppendLine($"Matching: {items.Count} items, ranked with lari items compared at {ToolText.Number(budget.UsdRate)} lari per dollar:");
        var rank = 0;
        foreach (var (line, over) in sorted)
        {
            var spent = line.Spent is { } amount
                ? $"spent {ToolText.Money(amount, line.Currency)} in {line.SpentCount} expenses"
                : "no search words, so no spending found";
            text.AppendLine($"{++rank}. {line.Name} ({line.Status}): planned {ToolText.Money(line.Amount, line.Currency)}, {spent}, "
                + $"still to spend {ToolText.Money(line.Remaining, line.Currency)}"
                + (over > 0 ? $", over the plan by {ToolText.Money(over, line.Currency)}" : "")
                + (line.Match is null ? "" : $"; search words: {line.Match}"));
        }

        _context.Link("budget");
        return text.ToString();
    }
}
