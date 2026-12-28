namespace SilverMoon.Application.Contracts;

public record PasteExpensesRequest
{
    /// <summary>Rows copied from the workbook: one line per row, cells separated by tabs.</summary>
    public required string Text { get; init; }
}
