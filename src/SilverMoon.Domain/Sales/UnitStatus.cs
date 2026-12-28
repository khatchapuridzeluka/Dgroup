namespace SilverMoon.Domain.Sales;

/// <summary>Never stored: it follows from the unit's deal, so it cannot disagree with it.</summary>
public enum UnitStatus
{
    Free,
    Reserved,
    Sold,
    Barter,
}
