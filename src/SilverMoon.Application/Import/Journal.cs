using SilverMoon.Application.Models;

namespace SilverMoon.Application.Import;

internal record Journal
{
    public required WorkbookSheet Sheet { get; init; }

    /// <summary>The row with the workbook's own totals, under the column titles.</summary>
    public required int TotalsRow { get; init; }
    public required IReadOnlyList<JournalLine> Lines { get; init; }
}
