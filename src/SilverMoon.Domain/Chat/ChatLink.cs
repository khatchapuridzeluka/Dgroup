namespace SilverMoon.Domain.Chat;

/// <summary>A page of the project the answer is based on, with the filters that show the same numbers.</summary>
public record ChatLink
{
    /// <summary>The page: expenses, units, sales, partners, budget or overview.</summary>
    public required string Page { get; init; }

    /// <summary>The page's filters as a query string without "?"; null for none.</summary>
    public string? Query { get; init; }
}
