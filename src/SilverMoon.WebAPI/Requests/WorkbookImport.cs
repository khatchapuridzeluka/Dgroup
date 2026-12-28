namespace SilverMoon.WebAPI.Requests;

public record WorkbookImport
{
    public IFormFile? File { get; init; }

    /// <summary>The new project's name.</summary>
    public string? Name { get; init; }

    /// <summary>Lari per one dollar.</summary>
    public decimal UsdRate { get; init; }
}
