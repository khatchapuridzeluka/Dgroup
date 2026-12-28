using SilverMoon.Application.Contracts;
using SilverMoon.Application.Models;
using SilverMoon.Domain.Common;

namespace SilverMoon.Application.Services;

internal static class MoneyTotals
{
    public static MoneyTotal Of(IEnumerable<ExpenseTotal> totals, UsdRates rates)
    {
        var count = 0;
        decimal gel = 0;
        decimal usd = 0;
        decimal allInGel = 0;
        decimal allInUsd = 0;
        foreach (var total in totals)
        {
            count += total.Count;
            var rate = rates.On(total.Date);
            if (total.Currency == Currency.USD)
            {
                usd += total.Amount;
                allInUsd += total.Amount;
                allInGel += total.Amount * rate;
            }
            else
            {
                gel += total.Amount;
                allInUsd += total.Amount / rate;
                allInGel += total.Amount;
            }
        }

        return new MoneyTotal { Count = count, Gel = gel, Usd = usd, AllInUsd = Money.Round(allInUsd), AllInGel = Money.Round(allInGel) };
    }

    /// <summary>One total per month from the first to the last month given, months without anything included.</summary>
    public static IReadOnlyList<MonthTotal> Months(IReadOnlyList<ExpenseTotal> totals, UsdRates rates)
    {
        if (totals.Count == 0)
        {
            return [];
        }

        var byMonth = totals.ToLookup(t => MonthOf(t.Date));
        return MonthRange(byMonth.Min(g => g.Key), byMonth.Max(g => g.Key))
            .Select(month => new MonthTotal { Month = month, Total = Of(byMonth[month], rates) })
            .ToList();
    }

    /// <summary>What was spent from the first month up to the end of each.</summary>
    public static IReadOnlyList<MonthTotal> Running(IReadOnlyList<MonthTotal> months)
    {
        var running = new List<MonthTotal>(months.Count);
        foreach (var month in months)
        {
            var before = running.LastOrDefault()?.Total;
            running.Add(new MonthTotal
            {
                Month = month.Month,
                Total = new MoneyTotal
                {
                    Count = (before?.Count ?? 0) + month.Total.Count,
                    Gel = (before?.Gel ?? 0) + month.Total.Gel,
                    Usd = (before?.Usd ?? 0) + month.Total.Usd,
                    AllInUsd = (before?.AllInUsd ?? 0) + month.Total.AllInUsd,
                    AllInGel = (before?.AllInGel ?? 0) + month.Total.AllInGel,
                },
            });
        }

        return running;
    }

    public static MoneyTotal Average(MoneyTotal total, int months)
    {
        var count = Math.Max(1, months);
        return new MoneyTotal
        {
            Count = total.Count / count,
            Gel = Money.Round(total.Gel / count),
            Usd = Money.Round(total.Usd / count),
            AllInUsd = Money.Round(total.AllInUsd / count),
            AllInGel = Money.Round(total.AllInGel / count),
        };
    }

    public static IReadOnlyList<CategoryTotal> Categories(IReadOnlyList<ExpenseTotal> totals, UsdRates rates)
    {
        return totals
            .GroupBy(t => t.CategoryId!.Value)
            .Select(g => new CategoryTotal { CategoryId = g.Key, Total = Of(g, rates) })
            .OrderByDescending(c => c.Total.AllInUsd)
            .ToList();
    }

    public static IEnumerable<DateOnly> MonthRange(DateOnly first, DateOnly last)
    {
        for (var month = first; month <= last; month = month.AddMonths(1))
        {
            yield return month;
        }
    }

    public static DateOnly MonthOf(DateOnly date)
    {
        return new DateOnly(date.Year, date.Month, 1);
    }
}
