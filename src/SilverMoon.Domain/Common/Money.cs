using System.Globalization;

namespace SilverMoon.Domain.Common;

/// <summary>Conversions between lari and dollars. The rate is always lari per one dollar, as people say it: 2.70.</summary>
public static class Money
{
    public static decimal InUsd(decimal amount, Currency currency, decimal gelPerUsd)
    {
        return currency == Currency.USD ? amount : Round(amount / gelPerUsd);
    }

    public static decimal Round(decimal amount)
    {
        return Math.Round(amount, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>An amount as the activity log writes it, for example ₾1,500 or $12.50.</summary>
    public static string Text(decimal amount, Currency currency)
    {
        var symbol = currency == Currency.USD ? "$" : "₾";
        var digits = Math.Abs(amount).ToString(amount == Math.Truncate(amount) ? "#,0" : "#,0.00", CultureInfo.InvariantCulture);
        return amount < 0 ? $"-{symbol}{digits}" : $"{symbol}{digits}";
    }
}
