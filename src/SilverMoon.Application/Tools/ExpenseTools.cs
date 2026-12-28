using System.ComponentModel;
using System.Globalization;
using System.Text;
using SilverMoon.Application.Contracts;
using SilverMoon.Application.Interfaces.Services;

namespace SilverMoon.Application.Tools;

public class ExpenseTools
{
    private const int MaxRows = 20;

    private readonly IExpenseService _expenses;
    private readonly IExpenseCategoryService _categories;
    private readonly ChatContext _context;

    public ExpenseTools(IExpenseService expenses, IExpenseCategoryService categories, ChatContext context)
    {
        _expenses = expenses;
        _categories = categories;
        _context = context;
    }

    [AgentTool("query_expenses")]
    [Description(
        "Adds up the project's expenses, the same way as the Expenses page, and returns the rows already ranked and summed. "
        + "Filters narrow the expenses; groupBy decides the rows: none lists the largest single expenses, month gives every month "
        + "in order with its rank, category, supplier, name and payer give the largest groups first. missing=amount finds the "
        + "expenses written down without an amount. Every row has its rank, its amounts "
        + "in lari and dollars, both together at the rate of each day, and its share. Use it for any question about spending.")]
    public async Task<string> QueryExpensesAsync(
        [Description("First day, yyyy-MM-dd; leave out for no start")] string? from,
        [Description("Last day, yyyy-MM-dd; leave out for no end")] string? to,
        [Description("A category's name or part of it, in Georgian, for example ხელფასი or ბეტონი")] string? category,
        [Description("A company, worker or detail, exactly or part of it")] string? supplier,
        [Description("Words looked for in the name, supplier, payer and note")] string? search,
        [Description("construction or other; leave out for both")] string? kind,
        [Description("none, month, category, supplier, name or payer (who paid it); none when left out")] string? groupBy,
        [Description("amount: only expenses without an amount; leave out for all")] string? missing,
        [Description("How many rows, 1 to 20; 10 when left out. Ignored for month, which gives every month")] int? top,
        CancellationToken cancellationToken)
    {
        if (!_context.TryCall("query_expenses"))
        {
            return ToolText.TooManyCalls;
        }

        if (!ToolText.TryDate(from, out var fromDate) || !ToolText.TryDate(to, out var toDate))
        {
            return "Not run: write the dates as yyyy-MM-dd.";
        }

        var categories = await _categories.GetAllAsync(_context.ProjectId, cancellationToken);
        ExpenseCategoryResponse? chosen = null;
        if (!string.IsNullOrWhiteSpace(category))
        {
            var matches = categories.Where(c => c.Name.Contains(category.Trim(), StringComparison.CurrentCultureIgnoreCase)).ToList();
            if (matches.Count != 1)
            {
                var exact = matches.FirstOrDefault(c => string.Equals(c.Name, category.Trim(), StringComparison.CurrentCultureIgnoreCase));
                if (exact is null)
                {
                    return $"Not run: {(matches.Count == 0 ? "no" : "more than one")} category matches '{category}'. The categories are: "
                        + string.Join(", ", categories.Select(c => c.Name)) + ".";
                }

                matches = [exact];
            }

            chosen = matches[0];
        }

        bool? isConstruction = kind?.Trim().ToLowerInvariant() switch
        {
            null or "" => null,
            "construction" => true,
            "other" => false,
            _ => null,
        };
        var query = new ExpenseQuery
        {
            From = fromDate,
            To = toDate,
            CategoryId = chosen?.Id,
            Supplier = string.IsNullOrWhiteSpace(supplier) ? null : supplier.Trim(),
            Search = string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
            IsConstruction = isConstruction,
            WithoutAmount = string.Equals(missing?.Trim(), "amount", StringComparison.OrdinalIgnoreCase) ? true : null,
        };
        var grouping = (groupBy ?? "none").Trim().ToLowerInvariant();
        var names = categories.ToDictionary(c => c.Id, c => c.Name);
        var text = new StringBuilder();
        text.AppendLine(Describe(query, chosen?.Name));

        if (grouping == "none")
        {
            var count = ToolText.Top(top, 10, MaxRows);
            var page = await _expenses.GetAsync(_context.ProjectId,
                query with { Sort = ExpenseSort.Amount, Ascending = false, PageSize = count }, cancellationToken);
            text.AppendLine($"All of them: {page.Total.Count} expenses, {ToolText.Total(page.Total)}.");
            text.AppendLine("The largest single expenses (lari and dollars compared at the rate of each day):");
            var rank = 0;
            foreach (var expense in page.Items)
            {
                var who = expense.Supplier is null ? "" : $", {expense.Supplier}";
                text.AppendLine($"{++rank}. {ToolText.Money(expense.Amount, expense.Currency)}, {expense.Name}{who}, "
                    + $"{names.GetValueOrDefault(expense.CategoryId)}, {ToolText.Date(expense.Date)}");
            }
        }
        else
        {
            var summary = await _expenses.GetSummaryAsync(_context.ProjectId, query, cancellationToken);
            text.AppendLine($"All of them: {summary.Total.Count} expenses, {ToolText.Total(summary.Total)}.");
            var rows = grouping switch
            {
                "month" => Ranked(summary.Months.Select(m => (Label: m.Month.ToString("MM.yyyy", CultureInfo.InvariantCulture), m.Total)), summary.Total, inOrder: true),
                "category" => Ranked(summary.Categories.Select(c => (Label: names.GetValueOrDefault(c.CategoryId, "?"), c.Total)), summary.Total),
                "supplier" => Ranked(summary.Suppliers.Select(s => (Label: s.Supplier, s.Total)), summary.Total),
                "name" => Ranked(summary.Names.Select(n => (Label: n.Name, n.Total)), summary.Total),
                "payer" => Ranked(summary.Payers.Select(n => (Label: n.PaidBy, n.Total)), summary.Total),
                _ => null,
            };
            if (rows is null)
            {
                return "Not run: groupBy must be none, month, category, supplier, name or payer.";
            }

            if (grouping == "month")
            {
                text.AppendLine($"Average per month: {ToolText.Total(summary.MonthAverage)}.");
            }

            text.AppendLine(grouping == "month" ? "Every month in order, each with its rank by size:" : "Largest first:");
            foreach (var row in grouping == "month" ? rows : rows.Take(ToolText.Top(top, 10, MaxRows)))
            {
                text.AppendLine(row);
            }

            if (grouping is "supplier" or "name" or "payer")
            {
                text.AppendLine("Only the largest are listed; a group that is not here is smaller than the last one.");
            }

            if (grouping == "payer")
            {
                text.AppendLine("Expenses without a payer written down are in none of these rows.");
            }
        }

        _context.Link("expenses", ToolText.Query(
            ("view", grouping == "none" ? null : "charts"),
            ("from", fromDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
            ("to", toDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
            ("category", chosen?.Id.ToString()),
            ("supplier", query.Supplier),
            ("search", query.Search),
            ("kind", isConstruction switch { true => "construction", false => "other", null => null }),
            ("noAmount", query.WithoutAmount == true ? "1" : null)));
        return text.ToString();
    }

    private static string Describe(ExpenseQuery query, string? category)
    {
        var filters = new List<string>();
        if (query.From is not null || query.To is not null)
        {
            filters.Add($"from {ToolText.Date(query.From)} to {ToolText.Date(query.To)}".Replace("no date", "any day"));
        }

        if (category is not null)
        {
            filters.Add($"category {category}");
        }

        if (query.Supplier is not null)
        {
            filters.Add($"supplier containing '{query.Supplier}'");
        }

        if (query.Search is not null)
        {
            filters.Add($"matching '{query.Search}'");
        }

        if (query.IsConstruction is { } construction)
        {
            filters.Add(construction ? "construction only" : "other expenses only");
        }

        if (query.WithoutAmount == true)
        {
            filters.Add("written down without an amount");
        }

        return filters.Count == 0 ? "Every expense of the project." : $"Expenses: {string.Join(", ", filters)}.";
    }

    private static List<string> Ranked(IEnumerable<(string Label, MoneyTotal Total)> groups, MoneyTotal whole, bool inOrder = false)
    {
        var list = groups.ToList();
        var ranks = list
            .Select((group, index) => (group.Total.AllInUsd, index))
            .OrderByDescending(g => g.AllInUsd)
            .Select((g, rank) => (g.index, rank: rank + 1))
            .ToDictionary(g => g.index, g => g.rank);
        return list
            .Select((group, index) => (ranks[index], $"#{ranks[index]} {group.Label}: {ToolText.Total(group.Total)}, "
                + $"{ToolText.Percent(group.Total.AllInUsd, whole.AllInUsd)} of all, {group.Total.Count} expenses"))
            .OrderBy(r => inOrder ? 0 : r.Item1)
            .Select(r => r.Item2)
            .ToList();
    }
}
