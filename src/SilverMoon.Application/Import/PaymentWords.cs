using System.Globalization;
using System.Text.RegularExpressions;

namespace SilverMoon.Application.Import;

/// <summary>The words in the journal that tell what a remark is about.</summary>
internal static partial class PaymentWords
{
    public static bool SaysBrought(string? text)
    {
        return text?.Contains("მოიტანა", StringComparison.Ordinal) == true;
    }

    public static bool IsAboutUtilities(string text)
    {
        return text.Contains("კომუნიკაცი", StringComparison.Ordinal) || text.Contains("კომუნალ", StringComparison.Ordinal);
    }

    public static bool IsAboutInterest(string text)
    {
        return text.Contains("პროცენტ", StringComparison.Ordinal);
    }

    /// <summary>The amounts written with a dollar sign: 8000 in "მოიტანა8000$".</summary>
    public static IReadOnlyList<decimal> Dollars(string? text)
    {
        return DollarAmount().Matches(text ?? "").Select(m => decimal.Parse(m.Groups[1].ValueSpan, CultureInfo.InvariantCulture)).ToList();
    }

    [GeneratedRegex(@"(\d+)\s*\$")]
    private static partial Regex DollarAmount();
}
