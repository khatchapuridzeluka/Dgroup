using System.ComponentModel;
using System.Text;
using SilverMoon.Application.Contracts;
using SilverMoon.Application.Interfaces.Services;
using SilverMoon.Domain.Sales;

namespace SilverMoon.Application.Tools;

public class UnitTools
{
    private const int MaxRows = 60;

    private readonly IUnitService _units;
    private readonly ChatContext _context;

    public UnitTools(IUnitService units, ChatContext context)
    {
        _units = units;
        _context = context;
    }

    [AgentTool("query_units")]
    [Description(
        "The project's apartments, commercial units and parking places, the same as the Units page: how many of each type are "
        + "sold, free, reserved or bartered with their area and value, then the units that match the filters, sorted and ranked, "
        + "each with its floor, area, price, price per square metre, state, buyer and what the buyer still owes. missing finds units "
        + "without a price or an area. Prices are in dollars.")]
    public async Task<string> QueryUnitsAsync(
        [Description("apartment, commercial or parking; leave out for all")] string? type,
        [Description("free, sold, reserved or barter; leave out for all")] string? status,
        [Description("Only this floor")] int? floor,
        [Description("price or area: only units without one; leave out for all")] string? missing,
        [Description("number, price, area or perM2; number when left out. price, area and perM2 put the largest first")] string? sortBy,
        [Description("How many units to list, 1 to 60; 20 when left out")] int? top,
        CancellationToken cancellationToken)
    {
        if (!_context.TryCall("query_units"))
        {
            return ToolText.TooManyCalls;
        }

        UnitType? unitType = Parse<UnitType>(type, "apartment", "commercial", "parking");
        UnitStatus? unitStatus = Parse<UnitStatus>(status, "free", "sold", "reserved", "barter");
        if (unitType is null && !string.IsNullOrWhiteSpace(type) || unitStatus is null && !string.IsNullOrWhiteSpace(status))
        {
            return "Not run: type must be apartment, commercial or parking, and status free, sold, reserved or barter.";
        }

        var list = await _units.GetAllAsync(_context.ProjectId, cancellationToken);
        var text = new StringBuilder("Every type of unit:\n");
        foreach (var summary in list.Types)
        {
            text.AppendLine($"{summary.Type}: {summary.Count} units, {summary.Sold} sold, {summary.Free} free, {summary.Reserved} reserved, "
                + $"{summary.Barter} barter; sold {ToolText.Number(summary.SoldArea)} m² for {ToolText.Usd(summary.SoldValue)}, "
                + $"free {ToolText.Number(summary.FreeArea)} m² worth {ToolText.Usd(summary.FreeValue)} at list prices"
                + (summary.AveragePerM2 is { } average ? $", sold on average at {ToolText.Usd(average)}/m²" : "") + ".");
        }

        var units = list.Units
            .Where(u => (unitType is null || u.Type == unitType) && (unitStatus is null || u.Status == unitStatus) && (floor is null || u.Floor == floor))
            .Where(u => (missing ?? "").Trim().ToLowerInvariant() switch
            {
                "price" => u.Price is null,
                "area" => u.Area is null,
                _ => true,
            })
            .ToList();
        var sorted = (sortBy ?? "number").Trim().ToLowerInvariant() switch
        {
            "price" => units.OrderByDescending(u => u.Price ?? -1),
            "area" => units.OrderByDescending(u => u.Area ?? -1),
            "perm2" => units.OrderByDescending(u => u.PricePerM2 ?? -1),
            _ => units.OrderBy(u => u.Type).ThenBy(u => u.Number),
        };
        var priced = units.Where(u => u.Area is > 0 && u.Price is not null).ToList();
        text.AppendLine($"Matching the filters: {units.Count} units"
            + (priced.Count == 0 ? "." : $", {ToolText.Number(priced.Sum(u => u.Area!.Value))} m², {ToolText.Usd(priced.Sum(u => u.Price!.Value))}, "
                + $"on average {ToolText.Usd(Math.Round(priced.Sum(u => u.Price!.Value) / priced.Sum(u => u.Area!.Value), 2))}/m²."));
        var rank = 0;
        foreach (var unit in sorted.Take(ToolText.Top(top, 20, MaxRows)))
        {
            var buyer = unit.BuyerName is null ? "" : $", buyer {unit.BuyerName}"
                + (unit.Remaining is > 0 ? $" owes {ToolText.Usd(unit.Remaining.Value)} ({unit.PaidPercent}% paid)" : "");
            text.AppendLine($"{++rank}. {unit.Type} N{unit.Number}, floor {unit.Floor?.ToString() ?? "-"}, "
                + $"{(unit.Area is { } area ? ToolText.Number(area) + " m²" : "no area")}, "
                + $"{(unit.Price is { } price ? ToolText.Usd(price) : "no price")}"
                + (unit.PricePerM2 is { } perM2 ? $" ({ToolText.Usd(perM2)}/m²)" : "") + $", {unit.Status}{buyer}");
        }

        _context.Link("units", ToolText.Query(("type", unitType?.ToString()), ("status", unitStatus?.ToString())));
        return text.ToString();
    }

    private static TEnum? Parse<TEnum>(string? text, params string[] names)
        where TEnum : struct, Enum
    {
        var value = text?.Trim();
        return value is not null && names.Contains(value, StringComparer.OrdinalIgnoreCase) && Enum.TryParse<TEnum>(value, true, out var parsed)
            ? parsed
            : null;
    }
}
