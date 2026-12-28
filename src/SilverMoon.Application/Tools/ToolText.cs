using System.Globalization;
using System.Text;
using SilverMoon.Application.Contracts;
using SilverMoon.Domain.Common;

namespace SilverMoon.Application.Tools;

/// <summary>How the tools write numbers for the model: always the same way, with the currency, so it never has to work one out.</summary>
internal static class ToolText
{
    public const string TooManyCalls = "Not run: this answer already used the most tool calls it may. Answer with what you have.";

    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    public static string Money(decimal amount, Currency currency)
    {
        return (amount < 0 ? "-" : "") + (currency == Currency.USD ? "$" : "₾") + Math.Abs(amount).ToString("#,0.##", Culture);
    }

    public static string Usd(decimal amount)
    {
        return Money(amount, Currency.USD);
    }

    public static string Number(decimal value)
    {
        return value.ToString("#,0.##", Culture);
    }

    public static string Percent(decimal part, decimal whole)
    {
        return whole == 0 ? "0%" : (part * 100 / whole).ToString("0.#", Culture) + "%";
    }

    public static string Date(DateOnly? date)
    {
        return date?.ToString("dd.MM.yyyy", Culture) ?? "no date";
    }

    /// <summary>A total of lari and dollars: both as they were paid, and both together at the rate of each day.</summary>
    public static string Total(MoneyTotal total)
    {
        var parts = new List<string>();
        if (total.Gel != 0)
        {
            parts.Add(Money(total.Gel, Currency.GEL));
        }

        if (total.Usd != 0)
        {
            parts.Add(Money(total.Usd, Currency.USD));
        }

        var paid = parts.Count == 0 ? "nothing" : string.Join(" and ", parts);
        return parts.Count < 2
            ? paid
            : $"{paid}; together {Money(total.AllInGel, Currency.GEL)} or {Money(total.AllInUsd, Currency.USD)} at the rate of each day";
    }

    public static string Query(params (string Name, string? Value)[] values)
    {
        var text = new StringBuilder();
        foreach (var (name, value) in values.Where(v => !string.IsNullOrEmpty(v.Value)))
        {
            text.Append(text.Length == 0 ? "" : "&").Append(name).Append('=').Append(Uri.EscapeDataString(value!));
        }

        return text.ToString();
    }

    public static bool TryDate(string? text, out DateOnly? date)
    {
        date = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        if (DateOnly.TryParseExact(text.Trim(), "yyyy-MM-dd", Culture, DateTimeStyles.None, out var parsed))
        {
            date = parsed;
            return true;
        }

        return false;
    }

    public static int Top(int? top, int fallback, int max)
    {
        return Math.Clamp(top ?? fallback, 1, max);
    }
}
