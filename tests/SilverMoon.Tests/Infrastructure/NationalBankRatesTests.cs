using SilverMoon.Infrastructure.ExchangeRates;

namespace SilverMoon.Tests.Infrastructure;

public class NationalBankRatesTests
{
    [Fact]
    public void Read_FindsTheRateOfOneDollar()
    {
        const string answer = """
            [{"date":"2025-01-22T00:00:00.000Z","currencies":[{"code":"USD","quantity":1,"rateFormated":"2.8515","diffFormated":"0.0063",
            "rate":2.8515,"name":"US Dollar","diff":0.0063,"date":"2025-01-21T17:01:01.932Z","validFromDate":"2025-01-22T00:00:00.000Z"}]}]
            """;

        Assert.Equal(2.8515m, NationalBankRates.Read(answer));
    }

    [Fact]
    public void Read_IsNull_WhenTheBankHasNoRate()
    {
        Assert.Null(NationalBankRates.Read("""[{"date":"1990-01-01T00:00:00.000Z","currencies":[]}]"""));
    }
}
