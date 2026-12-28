namespace SilverMoon.Application.Models;

public record ExportColumn
{
    public required string Title { get; init; }

    /// <summary>About how many characters fit.</summary>
    public required int Width { get; init; }
    public ExportFormat Format { get; init; } = ExportFormat.Text;

    /// <summary>Adds a formula under the column that sums the rows the filter shows.</summary>
    public bool HasTotal { get; init; }
}
