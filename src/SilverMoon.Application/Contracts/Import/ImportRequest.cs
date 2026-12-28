namespace SilverMoon.Application.Contracts;

public record ImportRequest
{
    /// <summary>The new project's name.</summary>
    public required string Name { get; init; }

    /// <summary>Lari per one dollar.</summary>
    public required decimal UsdRate { get; init; }
}
