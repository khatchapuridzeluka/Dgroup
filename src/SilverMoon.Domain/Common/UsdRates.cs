namespace SilverMoon.Domain.Common;

/// <summary>
/// The rate of every day there is one for. A day that is still missing uses the last rate before it, and the reserve rate is
/// only used while no rate is known at all.
/// </summary>
public class UsdRates
{
    private readonly IReadOnlyList<ExchangeRate> _rates;
    private readonly decimal _reserve;

    public UsdRates(IEnumerable<ExchangeRate> rates, decimal reserve)
    {
        _rates = rates.OrderBy(r => r.Date).ToList();
        _reserve = reserve;
    }

    /// <summary>For what is not paid yet or has no date.</summary>
    public decimal Latest => _rates.Count == 0 ? _reserve : _rates[^1].UsdRate;

    public decimal On(DateOnly? date)
    {
        if (date is null || _rates.Count == 0)
        {
            return Latest;
        }

        var low = 0;
        var high = _rates.Count;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (_rates[middle].Date <= date)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return _rates[Math.Max(0, low - 1)].UsdRate;
    }
}
