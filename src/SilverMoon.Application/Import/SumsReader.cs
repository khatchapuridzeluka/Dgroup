using SilverMoon.Application.Models;
using SilverMoon.Domain.Calculations;
using SilverMoon.Domain.Common;

namespace SilverMoon.Application.Import;

/// <summary>Reads the small sums of a spare sheet: a title, lines with amounts, and a total in lari.</summary>
internal static class SumsReader
{
    private const string Total = "ჯამი";
    private const string Left = "დარჩა";

    public static IReadOnlyList<ImportedCalculation> Read(WorkbookSheet sheet)
    {
        var calculations = new List<ImportedCalculation>();
        var title = sheet.Name;
        var lines = new List<CalculationLine>();
        for (var row = 1; row <= sheet.LastRow; row++)
        {
            var name = sheet.Words('D', row);
            if (name is null && sheet.Words('E', row) is { } next)
            {
                title = next;
                lines = [];
            }
            else if (name == Total && lines.Count > 0)
            {
                calculations.Add(new ImportedCalculation { Name = title, Currency = Currency.GEL, Lines = lines });
                lines = [];
            }
            else if (name is not null && sheet.Number('F', row) is { } amount)
            {
                lines.Add(new CalculationLine { Name = name, Amount = Money.Round(amount) });
            }
        }

        if (Balance(sheet) is { } balance)
        {
            calculations.Add(balance);
        }

        return calculations;
    }

    /// <summary>
    /// The sum beside the lists: the whole amount, what it was lowered by, and what is left. When the amount in the middle
    /// is worked out from the numbers above it, those become the lines.
    /// </summary>
    private static ImportedCalculation? Balance(WorkbookSheet sheet)
    {
        var numbers = Enumerable.Range(1, sheet.LastRow)
            .Select(row => (Name: sheet.Words('H', row), Amount: sheet.Number('I', row) ?? sheet.Number('J', row)))
            .Where(n => n.Name is not null && n.Amount is not null)
            .Select(n => new CalculationLine { Name = n.Name!, Amount = Money.Round(n.Amount!.Value) })
            .ToList();
        var left = numbers.FindIndex(n => n.Name == Left);
        if (left < 2 || numbers[0].Amount - numbers[left - 1].Amount != numbers[left].Amount)
        {
            return null;
        }

        var whole = numbers[0];
        var lowered = numbers[left - 1];
        var parts = numbers[1..(left - 1)];
        var isMadeOfParts = parts.Count > 1 && parts[0].Amount - parts.Skip(1).Sum(p => p.Amount) == lowered.Amount;
        return new ImportedCalculation
        {
            Name = lowered.Name,
            Currency = Currency.GEL,
            Lines = isMadeOfParts ? [whole, Minus(parts[0]), .. parts.Skip(1)] : [whole, Minus(lowered)],
        };
    }

    private static CalculationLine Minus(CalculationLine line)
    {
        return line with { Amount = -line.Amount };
    }
}
