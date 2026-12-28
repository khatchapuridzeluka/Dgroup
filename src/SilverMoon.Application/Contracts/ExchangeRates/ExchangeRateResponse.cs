namespace SilverMoon.Application.Contracts;

/// <summary>The newest official rate; both are null until the first one was received.</summary>
public record ExchangeRateResponse
{
    public DateOnly? Date { get; init; }

    /// <summary>Lari per one dollar.</summary>
    public decimal? UsdRate { get; init; }
}
