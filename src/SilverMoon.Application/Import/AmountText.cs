using System.Globalization;

namespace SilverMoon.Application.Import;

/// <summary>Reads an amount as Excel shows it, in either way of writing it: 1,500.50 or 1 500,50, with or without ₾ or $.</summary>
internal static class AmountText
{
    public static decimal? Read(string? text)
    {
        var digits = new string((text ?? "").Where(c => !char.IsWhiteSpace(c) && c is not ('₾' or '$')).ToArray());
        var comma = digits.LastIndexOf(',');
        var dot = digits.LastIndexOf('.');
        if (comma >= 0 && dot >= 0)
        {
            digits = comma > dot ? digits.Replace(".", "").Replace(',', '.') : digits.Replace(",", "");
        }
        else if (comma >= 0)
        {
            var isThousands = digits.Length - comma == 4 || digits.Count(c => c == ',') > 1;
            digits = digits.Replace(",", isThousands ? "" : ".");
        }

        return decimal.TryParse(digits, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount)
            ? amount
            : null;
    }
}
