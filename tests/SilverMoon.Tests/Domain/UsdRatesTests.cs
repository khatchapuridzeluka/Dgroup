using SilverMoon.Domain.Common;

namespace SilverMoon.Tests.Domain;

public class UsdRatesTests
{
    private readonly UsdRates _rates = new(
        [
            new ExchangeRate(new DateOnly(2026, 3, 10), 2.70m),
            new ExchangeRate(new DateOnly(2025, 1, 22), 2.85m),
            new ExchangeRate(new DateOnly(2025, 6, 1), 2.73m),
        ],
        2.5m);

    [Theory]
    [InlineData("2025-01-22", 2.85)]
    [InlineData("2025-05-31", 2.85)]
    [InlineData("2025-06-01", 2.73)]
    [InlineData("2027-01-01", 2.70)]
    [InlineData("2024-01-01", 2.85)]
    public void On_IsTheRateOfTheDay_OrTheLastOneBeforeIt(string date, decimal expected)
    {
        Assert.Equal(expected, _rates.On(DateOnly.ParseExact(date, "yyyy-MM-dd")));
    }

    [Fact]
    public void WithoutADate_TheLatestRateIsUsed()
    {
        Assert.Equal(2.70m, _rates.On(null));
    }

    [Fact]
    public void WithoutAnyRate_TheReserveIsUsed()
    {
        var none = new UsdRates([], 2.5m);

        Assert.Equal((2.5m, 2.5m), (none.Latest, none.On(new DateOnly(2025, 1, 22))));
    }
}
