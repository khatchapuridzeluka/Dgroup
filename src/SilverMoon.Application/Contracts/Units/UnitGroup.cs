namespace SilverMoon.Application.Contracts;

/// <summary>The units of one floor or of one range of sizes.</summary>
public record UnitGroup
{
    public int? Floor { get; init; }

    /// <summary>The smallest area in square metres; null when the range has no lower end.</summary>
    public int? FromArea { get; init; }

    /// <summary>The area the next range starts with; null when the range has no upper end.</summary>
    public int? ToArea { get; init; }
    public required int Sold { get; init; }
    public required int Reserved { get; init; }
    public required int Barter { get; init; }
    public required int Free { get; init; }

    /// <summary>Dollars per square metre the sold units went for.</summary>
    public decimal? SoldPerM2 { get; init; }

    /// <summary>Dollars per square metre asked for the free ones.</summary>
    public decimal? FreePerM2 { get; init; }
}
