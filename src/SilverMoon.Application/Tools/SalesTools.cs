using System.ComponentModel;
using System.Text;
using SilverMoon.Application.Contracts;
using SilverMoon.Application.Interfaces.Services;
using SilverMoon.Domain.Sales;

namespace SilverMoon.Application.Tools;

public class SalesTools
{
    private const int MaxRows = 50;
    private const int PaymentsShownUpTo = 3;

    private readonly IDealService _deals;
    private readonly ChatContext _context;

    public SalesTools(IDealService deals, ChatContext context)
    {
        _deals = deals;
        _context = context;
    }

    [AgentTool("query_sales")]
    [Description(
        "The buyers and their payments, the same as the Sales page: the totals of every sale (price, paid, still owed, the bank, "
        + "utility fees and VAT), then the deals that match, sorted and ranked, each with its buyer, unit, price, paid, owed, share "
        + "paid, mortgage, registration, last dated payment, bank, utility fee and VAT. When three deals or fewer match, every "
        + "payment is listed too. missing=date finds the payments without a date. Prices and payments are in dollars, utility "
        + "fees and VAT in lari. It never gives phone numbers.")]
    public async Task<string> QuerySalesAsync(
        [Description("A buyer's name or part of it")] string? buyer,
        [Description("owing, paid or all; all when left out")] string? state,
        [Description("remaining, paid, price, unit or vat (the most still without VAT first); remaining when left out")] string? sortBy,
        [Description("date: only deals with payments that have no date, and lists those payments; leave out for all")] string? missing,
        [Description("How many deals to list, 1 to 50; 15 when left out")] int? top,
        CancellationToken cancellationToken)
    {
        if (!_context.TryCall("query_sales"))
        {
            return ToolText.TooManyCalls;
        }

        var undatedOnly = string.Equals(missing?.Trim(), "date", StringComparison.OrdinalIgnoreCase);
        var list = await _deals.GetAllAsync(_context.ProjectId, cancellationToken);
        var totals = list.Totals;
        var text = new StringBuilder();
        text.AppendLine($"All sales: {totals.Sales} sold ({totals.FullyPaid} paid in full) for {ToolText.Usd(totals.Price)}; "
            + $"received {ToolText.Usd(totals.Paid)} ({totals.PaidPercent}%), still owed {ToolText.Usd(totals.Remaining)}. "
            + $"{totals.Payments} payments, {totals.PaymentsWithoutDate} of them ({ToolText.Usd(totals.PaidWithoutDate)}) without a date.");
        text.AppendLine($"Bank: {ToolText.Usd(totals.BankAmount)} brought in, {ToolText.Usd(totals.BankPlanned)} planned"
            + (totals.BankMissing is { } missingToTarget ? $", {ToolText.Usd(missingToTarget)} missing to the target." : "."));
        text.AppendLine($"Utility fees: ₾{ToolText.Number(totals.UtilityPaid)} paid, ₾{ToolText.Number(totals.UtilityDue)} still due.");
        text.AppendLine($"VAT: paid on ₾{ToolText.Number(totals.VatPaid)} of sales, not paid yet on ₾{ToolText.Number(totals.VatPending)}. "
            + "These are the amounts the VAT is due on, not the tax itself.");

        var deals = list.Deals
            .Where(d => string.IsNullOrWhiteSpace(buyer) || d.BuyerName.Contains(buyer.Trim(), StringComparison.CurrentCultureIgnoreCase))
            .Where(d => (state ?? "all").Trim().ToLowerInvariant() switch
            {
                "owing" => d.Kind == DealKind.Sale && !d.IsPaid,
                "paid" => d.Kind == DealKind.Sale && d.IsPaid,
                _ => true,
            })
            .Where(d => !undatedOnly || d.Payments.Any(p => p.Date is null))
            .ToList();
        var sorted = (sortBy ?? "remaining").Trim().ToLowerInvariant() switch
        {
            "paid" => deals.OrderByDescending(d => d.Paid),
            "price" => deals.OrderByDescending(d => d.Price),
            "unit" => deals.OrderBy(d => d.UnitType).ThenBy(d => d.UnitNumber),
            "vat" => deals.OrderByDescending(d => d.Accounting.VatPending ?? 0),
            _ => deals.OrderByDescending(d => d.Remaining),
        };
        var sales = deals.Where(d => d.Kind == DealKind.Sale).ToList();
        text.AppendLine($"Matching: {deals.Count} deals; their sales add up to {ToolText.Usd(sales.Sum(d => d.Price))}, "
            + $"paid {ToolText.Usd(sales.Sum(d => d.Paid))}, owed {ToolText.Usd(sales.Sum(d => d.Remaining))}.");
        if (undatedOnly)
        {
            var undated = deals.SelectMany(d => d.Payments).Where(p => p.Date is null).ToList();
            text.AppendLine($"Their payments without a date: {undated.Count}, {ToolText.Usd(undated.Sum(p => p.Amount))}.");
        }

        var rank = 0;
        foreach (var deal in sorted.Take(ToolText.Top(top, 15, MaxRows)))
        {
            var last = deal.Payments.Where(p => p.Date is not null).Select(p => p.Date).Max();
            text.AppendLine($"{++rank}. {deal.BuyerName}, {deal.UnitType} N{deal.UnitNumber}, {deal.Kind}: price {ToolText.Usd(deal.Price)}, "
                + $"paid {ToolText.Usd(deal.Paid)} ({deal.PaidPercent}%), owes {ToolText.Usd(deal.Remaining)}, "
                + $"{(deal.IsMortgage ? "mortgage" : "no mortgage")}, {(deal.IsRegistered ? "registered" : "not registered")}, "
                + $"last dated payment {ToolText.Date(last)}{Accounting(deal.Accounting)}");
            var shown = deals.Count <= PaymentsShownUpTo ? deal.Payments : undatedOnly ? deal.Payments.Where(p => p.Date is null).ToList() : [];
            foreach (var payment in shown)
            {
                text.AppendLine($"   - {ToolText.Usd(payment.Amount)} on {ToolText.Date(payment.Date)}");
            }
        }

        var listed = (state ?? "all").Trim().ToLowerInvariant() is "owing" or "paid" ? state!.Trim().ToLowerInvariant() : null;
        _context.Link("sales", deals.Count == 1
            ? ToolText.Query(("deal", deals[0].Id.ToString()))
            : undatedOnly
                ? ToolText.Query(("tab", "payments"), ("undated", "1"))
                : ToolText.Query(("state", listed), ("sort", (sortBy ?? "remaining").Trim().ToLowerInvariant() == "unit" ? null : "remaining")));
        return text.ToString();
    }

    private static string Accounting(DealAccounting accounting)
    {
        var parts = new List<string>();
        if (accounting.BankAmount is > 0 || accounting.BankPlanned is > 0)
        {
            parts.Add($"bank {ToolText.Usd(accounting.BankAmount ?? 0)} in, {ToolText.Usd(accounting.BankPlanned ?? 0)} planned");
        }

        if (accounting.UtilityFee is > 0)
        {
            parts.Add($"utility fee ₾{ToolText.Number(accounting.UtilityFee.Value)} {(accounting.IsUtilityFeePaid ? "paid" : "not paid")}");
        }

        if (accounting.VatPaid is > 0)
        {
            parts.Add($"VAT paid on ₾{ToolText.Number(accounting.VatPaid.Value)}"
                + (string.IsNullOrWhiteSpace(accounting.VatPeriod) ? "" : $" ({accounting.VatPeriod})"));
        }

        if (accounting.VatPending is > 0)
        {
            parts.Add($"VAT not paid yet on ₾{ToolText.Number(accounting.VatPending.Value)}");
        }

        return parts.Count == 0 ? "" : "; " + string.Join(", ", parts);
    }
}
