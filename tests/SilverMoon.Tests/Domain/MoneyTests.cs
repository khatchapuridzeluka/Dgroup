using SilverMoon.Domain.Common;

namespace SilverMoon.Tests.Domain;

public class MoneyTests
{
    [Fact]
    public void Lari_BecomeDollarsAtTheRate_AndDollarsStay()
    {
        Assert.Equal(37.04m, Money.InUsd(100, Currency.GEL, 2.70m));
        Assert.Equal(100m, Money.InUsd(100, Currency.USD, 2.70m));
    }

    [Theory]
    [InlineData(1500, Currency.GEL, "₾1,500")]
    [InlineData(12.5, Currency.USD, "$12.50")]
    [InlineData(-4000, Currency.USD, "-$4,000")]
    public void Text_HasTheCurrencyAndCommas(decimal amount, Currency currency, string expected)
    {
        Assert.Equal(expected, Money.Text(amount, currency));
    }
}
