using System.Globalization;
using System.Text.Json;
using SilverMoon.Application.Interfaces;

namespace SilverMoon.Infrastructure.ExchangeRates;

/// <summary>The official rates of the National Bank of Georgia. Only the date is sent.</summary>
public class NationalBankRates(HttpClient http) : IExchangeRateSource
{
    public async Task<decimal?> GetUsdRateAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        var day = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var answer = await http.GetStringAsync($"gw/api/ct/monetarypolicy/currencies/en/json/?currencies=USD&date={day}", cancellationToken);
        return Read(answer);
    }

    internal static decimal? Read(string answer)
    {
        using var json = JsonDocument.Parse(answer);
        foreach (var day in json.RootElement.EnumerateArray())
        {
            foreach (var currency in day.GetProperty("currencies").EnumerateArray())
            {
                if (currency.GetProperty("code").GetString() == "USD")
                {
                    return currency.GetProperty("rate").GetDecimal() / currency.GetProperty("quantity").GetDecimal();
                }
            }
        }

        return null;
    }
}
