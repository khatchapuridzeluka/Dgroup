using System.Text.RegularExpressions;
using SilverMoon.Application.Models;

namespace SilverMoon.Application.Import;

/// <summary>Finds each sheet by what is in it, because people rename sheets and move them around.</summary>
internal static partial class SheetFinder
{
    private const int HeaderRows = 10;
    private const int EnoughRows = 3;

    /// <summary>The expense journal and the row its column titles are in.</summary>
    public static (WorkbookSheet Sheet, int HeaderRow)? Journal(Workbook workbook)
    {
        foreach (var sheet in workbook.Sheets)
        {
            for (var row = 1; row <= HeaderRows; row++)
            {
                if (sheet.Words('C', row) == "მასალის დასახელება")
                {
                    return (sheet, row);
                }
            }
        }

        return null;
    }

    /// <summary>The sales sheet: "ბინა N1" in column C with the price in I and the payments after it.</summary>
    public static WorkbookSheet? Sales(Workbook workbook)
    {
        return workbook.Sheets.FirstOrDefault(sheet =>
            Rows(sheet).Count(row => ApartmentNumber(sheet.Words('C', row)) is not null && sheet.Number('I', row) is not null) >= EnoughRows);
    }

    /// <summary>The shorter list of the same units: "ბინა" in column B, "N1" in C.</summary>
    public static WorkbookSheet? Register(Workbook workbook)
    {
        return workbook.Sheets.FirstOrDefault(sheet =>
            Rows(sheet).Count(row => sheet.Words('B', row) == "ბინა" && Number(sheet.Words('C', row)) is not null) >= EnoughRows);
    }

    /// <summary>The partners' and the bank's money, the interest paid to them and the planned costs.</summary>
    public static (WorkbookSheet Sheet, int HeaderRow)? Money(Workbook workbook)
    {
        foreach (var sheet in workbook.Sheets)
        {
            for (var row = 1; row <= HeaderRows; row++)
            {
                if (sheet.Words('I', row) == "გასტუმრება პროცენტი")
                {
                    return (sheet, row);
                }
            }
        }

        return null;
    }

    /// <summary>The sheet with small sums: lines in D with amounts in F, each list ending with "ჯამი".</summary>
    public static WorkbookSheet? Sums(Workbook workbook)
    {
        return workbook.Sheets.FirstOrDefault(sheet =>
            Rows(sheet).Any(row => sheet.Words('D', row) == "ჯამი" && sheet.Number('F', row) is not null));
    }

    /// <summary>1 for "ბინა N1"; null for any other text.</summary>
    public static int? ApartmentNumber(string? text)
    {
        return text is not null && text.StartsWith("ბინა ", StringComparison.Ordinal) ? Number(text["ბინა ".Length..]) : null;
    }

    /// <summary>1 for "N1" and "N=1"; null for any other text.</summary>
    public static int? Number(string? text)
    {
        var match = UnitNumber().Match(text ?? "");
        return match.Success ? int.Parse(match.Groups[1].ValueSpan) : null;
    }

    private static IEnumerable<int> Rows(WorkbookSheet sheet)
    {
        return Enumerable.Range(1, sheet.LastRow);
    }

    [GeneratedRegex(@"^N\s*=?\s*(\d{1,4})$")]
    private static partial Regex UnitNumber();
}
