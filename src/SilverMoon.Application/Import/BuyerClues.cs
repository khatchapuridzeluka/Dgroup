using System.Globalization;
using System.Text.RegularExpressions;
using SilverMoon.Domain.Sales;

namespace SilverMoon.Application.Import;

/// <summary>
/// What a short text says about a buyer: "მე-2.ს.53კვ კობა" is the second floor, 53 square metres and კობა. One clue can
/// be wrong (people mix up floors), so a unit is found by how many of them fit.
/// </summary>
internal partial record BuyerClues
{
    private const decimal WholeNumberTolerance = 0.5m;
    private const decimal DecimalTolerance = 0.2m;
    private const int ByNameOrArea = 3;
    private const int ByFloor = 2;

    private static readonly Dictionary<string, int> FloorWords = new()
    {
        ["მეორე"] = 2,
        ["მესამე"] = 3,
        ["მეოთხე"] = 4,
        ["მეხუთე"] = 5,
        ["მეექვსე"] = 6,
    };

    public int? Floor { get; init; }
    public bool IsCommercial { get; init; }
    public required IReadOnlyList<decimal> Areas { get; init; }
    public required IReadOnlyList<string> Words { get; init; }

    /// <summary>The text names a floor or the commercial space, which no expense outside the construction columns does.</summary>
    public bool IsAboutUnit => Floor is not null || IsCommercial;

    public static BuyerClues Read(string text)
    {
        var spaced = FloorName().Replace(text, " ");
        var number = FloorNumber().Match(text);
        var words = GeorgianWord().Matches(spaced).Select(m => m.Value).ToList();
        var floorWord = words.Find(FloorWords.ContainsKey);
        var withoutFloor = FloorNumber().Replace(spaced, " ");
        return new BuyerClues
        {
            Floor = number.Success
                ? int.Parse(number.Groups[1].ValueSpan, CultureInfo.InvariantCulture)
                : floorWord is null ? null : FloorWords[floorWord],
            IsCommercial = words.Any(w => w.StartsWith("კომერციულ", StringComparison.Ordinal)),
            Areas = AreaNumber().Matches(withoutFloor)
                .Select(m => decimal.Parse(m.Value.Replace(',', '.'), CultureInfo.InvariantCulture))
                .ToList(),
            Words = words.Where(w => !FloorWords.ContainsKey(w)).ToList(),
        };
    }

    /// <summary>Whether the text is about a unit or names one of these buyers.</summary>
    public bool IsAbout(IReadOnlyList<string> buyers)
    {
        return IsAboutUnit || buyers.Any(name => Words.Any(word => PersonNames.Mentions(word, name)));
    }

    /// <summary>The position of the unit these clues fit best; null when none fits well enough.</summary>
    public int? Find(IReadOnlyList<ImportedUnit> units)
    {
        var best = units
            .Select((unit, index) => (Index: index, Score: Score(unit)))
            .Where(u => u.Score >= ByNameOrArea)
            .OrderByDescending(u => u.Score)
            .Cast<(int Index, int Score)?>()
            .FirstOrDefault();
        return best?.Index;
    }

    /// <summary>How well the unit fits: 3 for its buyer's name, 3 for its area and 2 for its floor; 0 when it cannot be meant.</summary>
    public int Score(ImportedUnit unit)
    {
        if (unit.Deal is null || unit.Type == UnitType.Parking || (IsCommercial && unit.Type != UnitType.Commercial))
        {
            return 0;
        }

        var score = IsCommercial ? ByNameOrArea : 0;
        if (unit.Deal.Names.Any(name => Words.Any(word => PersonNames.Mentions(word, name))))
        {
            score += ByNameOrArea;
        }

        if (Areas.Any(a => IsArea(a, unit.Area)))
        {
            score += ByNameOrArea;
        }

        return Floor is not null && Floor == unit.Floor ? score + ByFloor : score;
    }

    /// <summary>How far the written area is from the unit's; two units can fit, and the closer one is meant.</summary>
    public decimal AreaDifference(ImportedUnit unit)
    {
        return unit.Area is { } area && Areas.Count > 0 ? Areas.Min(a => Math.Abs(a - area)) : decimal.MaxValue;
    }

    /// <summary>People write 52 or 53 for 52.8, and 52.7 for 52.79.</summary>
    private static bool IsArea(decimal written, decimal? area)
    {
        if (area is null)
        {
            return false;
        }

        var difference = area.Value - written;
        return written == Math.Truncate(written)
            ? difference is > -WholeNumberTolerance and < 1
            : Math.Abs(difference) <= DecimalTolerance;
    }

    [GeneratedRegex("სართულ(იმ|ი|მა)?|სარ\\.")]
    private static partial Regex FloorName();

    [GeneratedRegex(@"მე\s*-?\s*(\d)(?!\d)")]
    private static partial Regex FloorNumber();

    [GeneratedRegex(@"(?<!\d)(?<!\d[.,])\d{2,3}(?:[.,]\d{1,2})?(?![\d$])")]
    private static partial Regex AreaNumber();

    [GeneratedRegex("[ა-ჰ]{3,}")]
    private static partial Regex GeorgianWord();
}
