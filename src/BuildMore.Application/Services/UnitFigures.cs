using BuildMore.Application.Contracts;
using BuildMore.Domain.Sales;

namespace BuildMore.Application.Services;

/// <summary>Units with what their deals say about them, and the totals every page shows from the same numbers.</summary>
internal static class UnitFigures
{
    private static readonly int[] SizeEnds = [50, 60, 75, 100];

    public static IReadOnlyList<UnitResponse> List(IReadOnlyList<Unit> units, IReadOnlyList<Deal> deals)
    {
        var byUnit = deals.ToDictionary(d => d.UnitId);
        return units.Select(u => One(u, byUnit.GetValueOrDefault(u.Id))).ToList();
    }

    public static UnitResponse One(Unit unit, Deal? deal)
    {
        var price = deal is { Price: > 0 } ? deal.Price : unit.Price;
        return new UnitResponse
        {
            Id = unit.Id,
            Type = unit.Type,
            Number = unit.Number,
            Floor = unit.Floor,
            Area = unit.Area,
            ListPrice = unit.Price,
            Price = price,
            PricePerM2 = PerM2(price, unit.Area),
            Status = Unit.StatusFor(deal?.Kind),
            Note = unit.Note,
            PlanAt = unit.PlanAt,
            DealId = deal?.Id,
            BuyerName = deal?.BuyerName,
            Remaining = deal?.Remaining,
            PaidPercent = deal is { Price: > 0 } ? PaidPercent(deal.Paid, deal.Price) : null,
        };
    }

    public static IReadOnlyList<UnitTypeSummary> Types(IReadOnlyList<UnitResponse> units)
    {
        return units
            .GroupBy(u => u.Type)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var sold = g.Where(u => u.Status == UnitStatus.Sold).ToList();
                var free = g.Where(u => u.Status == UnitStatus.Free).ToList();
                return new UnitTypeSummary
                {
                    Type = g.Key,
                    Count = g.Count(),
                    Area = Area(g),
                    Sold = sold.Count,
                    Free = free.Count,
                    Reserved = g.Count(u => u.Status == UnitStatus.Reserved),
                    Barter = g.Count(u => u.Status == UnitStatus.Barter),
                    SoldArea = Area(sold),
                    SoldValue = Value(sold),
                    FreeArea = Area(free),
                    FreeValue = Value(free),
                    AveragePerM2 = PerM2(Value(sold), Area(sold)),
                };
            })
            .ToList();
    }

    public static IReadOnlyList<FloorSummary> Floors(IReadOnlyList<UnitResponse> units)
    {
        return units
            .GroupBy(u => u.Floor)
            .OrderByDescending(g => g.Key ?? int.MinValue)
            .Select(g =>
            {
                var sold = g.Where(u => u.Status == UnitStatus.Sold).ToList();
                var free = g.Where(u => u.Status == UnitStatus.Free).ToList();
                return new FloorSummary
                {
                    Floor = g.Key,
                    Count = g.Count(),
                    Sold = sold.Count,
                    Free = free.Count,
                    Area = Area(g),
                    SoldValue = Value(sold),
                    FreeValue = Value(free),
                    AveragePerM2 = PerM2(Value(sold), Area(sold)),
                };
            })
            .ToList();
    }

    public static UnitAnalyticsResponse Analytics(IReadOnlyList<UnitResponse> units)
    {
        var sold = units.Where(u => u.Status == UnitStatus.Sold).ToList();
        var value = Value(sold);
        var remaining = sold.Sum(u => u.Remaining ?? 0);
        var ends = SizeEnds.Select(end => (int?)end).ToList();
        return new UnitAnalyticsResponse
        {
            All = Group(units),
            LowestSoldPerM2 = sold.Min(u => u.PricePerM2),
            HighestSoldPerM2 = sold.Max(u => u.PricePerM2),
            Received = value - remaining,
            Remaining = remaining,
            FreeValue = Value(units.Where(u => u.Status == UnitStatus.Free)),
            Floors = units
                .Where(u => u.Floor is not null)
                .GroupBy(u => u.Floor)
                .OrderByDescending(g => g.Key)
                .Select(g => Group(g.ToList()) with { Floor = g.Key })
                .ToList(),
            Sizes = ends.Prepend(null).Zip(ends.Append(null))
                .Select(range => (From: range.First, To: range.Second, Units: units
                    .Where(u => u.Area is > 0 && (range.First is null || u.Area >= range.First) && (range.Second is null || u.Area < range.Second))
                    .ToList()))
                .Where(range => range.Units.Count > 0)
                .Select(range => Group(range.Units) with { FromArea = range.From, ToArea = range.To })
                .ToList(),
        };
    }

    public static decimal? PerM2(decimal? price, decimal? area)
    {
        return price is > 0 && area is > 0 ? Checks.Cents(price.Value / area.Value) : null;
    }

    public static int PaidPercent(decimal paid, decimal price)
    {
        return price <= 0 ? 0 : (int)Math.Clamp(Math.Round(paid / price * 100, MidpointRounding.AwayFromZero), 0, 100);
    }

    private static UnitGroup Group(IReadOnlyList<UnitResponse> units)
    {
        return new UnitGroup
        {
            Sold = units.Count(u => u.Status == UnitStatus.Sold),
            Reserved = units.Count(u => u.Status == UnitStatus.Reserved),
            Barter = units.Count(u => u.Status == UnitStatus.Barter),
            Free = units.Count(u => u.Status == UnitStatus.Free),
            SoldPerM2 = Average(units, UnitStatus.Sold),
            FreePerM2 = Average(units, UnitStatus.Free),
        };
    }

    private static decimal? Average(IEnumerable<UnitResponse> units, UnitStatus status)
    {
        var priced = units.Where(u => u.Status == status && u.PricePerM2 is not null).ToList();
        return PerM2(Value(priced), Area(priced));
    }

    private static decimal Area(IEnumerable<UnitResponse> units)
    {
        return units.Sum(u => u.Area ?? 0);
    }

    private static decimal Value(IEnumerable<UnitResponse> units)
    {
        return units.Sum(u => u.Price ?? 0);
    }
}
