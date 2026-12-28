namespace SilverMoon.Domain.Common;

/// <summary>The National Bank's official rate of one day: lari per one dollar.</summary>
public class ExchangeRate
{
    private ExchangeRate()
    {
    }

    public ExchangeRate(DateOnly date, decimal usdRate)
    {
        Date = date;
        UsdRate = usdRate;
    }

    public DateOnly Date { get; private set; }

    public decimal UsdRate { get; private set; }
}
