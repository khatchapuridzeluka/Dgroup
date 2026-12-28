using BuildMore.Domain.Activity;
using BuildMore.Domain.Common;

namespace BuildMore.Domain.Sales;

/// <summary>An apartment, a commercial space or a parking spot. Its number is unique among the project's units of the same type.</summary>
public class Unit : TrackedRecord
{
    public const int MaxNoteLength = 500;

    private Unit()
    {
    }

    public Unit(Guid id, Guid projectId, UnitType type, int number, int? floor, decimal? area, decimal? price, string? note)
        : base(id, projectId)
    {
        Edit(type, number, floor, area, price, note);
    }

    public UnitType Type { get; private set; }

    public int Number { get; private set; }

    public int? Floor { get; private set; }

    /// <summary>Square metres.</summary>
    public decimal? Area { get; private set; }

    /// <summary>The list price in dollars; once the unit is sold, the deal's own price counts instead.</summary>
    public decimal? Price { get; private set; }

    public string? Note { get; private set; }

    /// <summary>When its plan picture was last uploaded; null without one.</summary>
    public DateTimeOffset? PlanAt { get; private set; }

    public override RecordType RecordType => RecordType.Unit;

    public override string Title => Label(Type, Number);

    public void Edit(UnitType type, int number, int? floor, decimal? area, decimal? price, string? note)
    {
        Type = type;
        Number = number;
        Floor = floor;
        Area = area;
        Price = price;
        Note = Text.OrNull(note);
    }

    public void SetPlan(DateTimeOffset? at)
    {
        PlanAt = at;
    }

    public void ChangePrice(decimal price)
    {
        Price = price;
    }

    public static UnitStatus StatusFor(DealKind? deal)
    {
        return deal switch
        {
            DealKind.Sale => UnitStatus.Sold,
            DealKind.Reservation => UnitStatus.Reserved,
            DealKind.Barter => UnitStatus.Barter,
            _ => UnitStatus.Free,
        };
    }

    public static string Label(UnitType type, int number)
    {
        return type switch
        {
            UnitType.Commercial => $"კომერციული N{number}",
            UnitType.Parking => $"ავტოსადგომი N{number}",
            _ => $"ბინა N{number}",
        };
    }
}
