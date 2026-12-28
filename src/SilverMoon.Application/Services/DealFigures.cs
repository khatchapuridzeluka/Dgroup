using SilverMoon.Application.Contracts;
using SilverMoon.Domain.Projects;
using SilverMoon.Domain.Sales;

namespace SilverMoon.Application.Services;

internal static class DealFigures
{
    private const int LargestDebtCount = 5;
    private static readonly int[] ProgressSteps = [100, 75, 50, 25, 0];

    public static DealResponse One(Deal deal)
    {
        var unit = deal.Unit ?? throw new InvalidOperationException($"Deal {deal.Id} was loaded without its unit.");
        return new DealResponse
        {
            Id = deal.Id,
            UnitId = deal.UnitId,
            UnitType = unit.Type,
            UnitNumber = unit.Number,
            Floor = unit.Floor,
            Area = unit.Area,
            Kind = deal.Kind,
            BuyerName = deal.BuyerName,
            Phone = deal.Phone,
            Price = deal.Price,
            PricePerM2 = UnitFigures.PerM2(deal.Price, unit.Area),
            Paid = deal.Paid,
            Remaining = deal.Remaining,
            PaidPercent = UnitFigures.PaidPercent(deal.Paid, deal.Price),
            IsPaid = deal.IsPaid,
            SignedOn = deal.SignedOn,
            IsMortgage = deal.IsMortgage,
            IsRegistered = deal.IsRegistered,
            Note = deal.Note,
            Accounting = new DealAccounting
            {
                BankAmount = deal.BankAmount,
                BankPlanned = deal.BankPlanned,
                UtilityFee = deal.UtilityFee,
                IsUtilityFeePaid = deal.IsUtilityFeePaid,
                VatPaid = deal.VatPaid,
                VatPeriod = deal.VatPeriod,
                VatPending = deal.VatPending,
            },
            Payments = InOrder(deal.Payments).Select(ToResponse).ToList(),
        };
    }

    public static DealTotals Totals(IReadOnlyList<Deal> deals, Project project)
    {
        var sales = deals.Where(d => d.Kind == DealKind.Sale).ToList();
        var payments = deals.SelectMany(d => d.Payments).Where(p => !p.IsDeleted).ToList();
        var price = sales.Sum(d => d.Price);
        var paid = sales.Sum(d => d.Paid);
        var bankAmount = deals.Sum(d => d.BankAmount ?? 0);
        var bankPlanned = deals.Sum(d => d.BankPlanned ?? 0);

        return new DealTotals
        {
            Sales = sales.Count,
            FullyPaid = sales.Count(d => d.IsPaid),
            Price = price,
            Paid = paid,
            Remaining = sales.Sum(d => d.Remaining),
            PaidPercent = UnitFigures.PaidPercent(paid, price),
            Payments = payments.Count,
            PaymentsWithoutDate = payments.Count(p => p.Date is null),
            PaidWithoutDate = payments.Where(p => p.Date is null).Sum(p => p.Amount),
            BankAmount = bankAmount,
            BankPlanned = bankPlanned,
            BankMissing = project.BankTarget is { } target ? Math.Max(0, target - bankAmount - bankPlanned) : null,
            UtilityPaid = deals.Where(d => d.IsUtilityFeePaid).Sum(d => d.UtilityFee ?? 0),
            UtilityDue = deals.Where(d => !d.IsUtilityFeePaid).Sum(d => d.UtilityFee ?? 0),
            VatPaid = deals.Sum(d => d.VatPaid ?? 0),
            VatPending = deals.Sum(d => d.VatPending ?? 0),
        };
    }

    public static DealAnalyticsResponse Analytics(IReadOnlyList<Deal> deals)
    {
        var sales = deals.Where(d => d.Kind == DealKind.Sale).ToList();
        var payments = sales.SelectMany(d => d.Payments).Where(p => !p.IsDeleted).ToList();
        var months = Months(payments);
        return new DealAnalyticsResponse
        {
            AveragePrice = Average(sales.Sum(d => d.Price), sales.Count),
            AveragePayment = Average(payments.Sum(p => p.Amount), payments.Count),
            MonthAverage = Average(months.Sum(m => m.Amount), months.Count),
            LargestDebts = sales.Select(d => d.Remaining).OrderDescending().Take(LargestDebtCount).Sum(),
            Months = months,
            Progress = ProgressSteps
                .Select(step => Group(sales.Where(d => StepOf(d) == step)) with { FromPercent = step })
                .Where(g => g.Count > 0)
                .ToList(),
            WithMortgage = Group(sales.Where(d => d.IsMortgage)),
            WithoutMortgage = Group(sales.Where(d => !d.IsMortgage)),
            Registered = Group(sales.Where(d => d.IsRegistered)),
            NotRegistered = Group(sales.Where(d => !d.IsRegistered)),
        };
    }

    private static int StepOf(Deal deal)
    {
        return deal.IsPaid ? ProgressSteps[0] : ProgressSteps.Skip(1).First(step => deal.Paid * 100 >= deal.Price * step || step == 0);
    }

    private static DealGroup Group(IEnumerable<Deal> deals)
    {
        var list = deals.ToList();
        return new DealGroup
        {
            Count = list.Count,
            Price = list.Sum(d => d.Price),
            Paid = list.Sum(d => d.Paid),
            Remaining = list.Sum(d => d.Remaining),
        };
    }

    private static decimal? Average(decimal sum, int count)
    {
        return count == 0 ? null : Checks.Cents(sum / count);
    }

    private static IReadOnlyList<ReceivedMonth> Months(IReadOnlyList<Payment> payments)
    {
        var byMonth = payments.Where(p => p.Date is not null).ToLookup(p => MoneyTotals.MonthOf(p.Date!.Value));
        return byMonth.Count == 0
            ? []
            : MoneyTotals.MonthRange(byMonth.Min(g => g.Key), byMonth.Max(g => g.Key))
                .Select(month => new ReceivedMonth { Month = month, Count = byMonth[month].Count(), Amount = byMonth[month].Sum(p => p.Amount) })
                .ToList();
    }

    private static IEnumerable<Payment> InOrder(IReadOnlyList<Payment> payments)
    {
        var active = payments.Where(p => !p.IsDeleted).ToList();
        return active.Any(p => p.Date is null)
            ? active.OrderBy(p => p.Id)
            : active.OrderBy(p => p.Date).ThenBy(p => p.Id);
    }

    private static PaymentResponse ToResponse(Payment payment)
    {
        return new PaymentResponse
        {
            Id = payment.Id,
            DealId = payment.DealId,
            Amount = payment.Amount,
            Date = payment.Date,
            Method = payment.Method,
            Note = payment.Note,
            Source = payment.Source,
        };
    }
}
