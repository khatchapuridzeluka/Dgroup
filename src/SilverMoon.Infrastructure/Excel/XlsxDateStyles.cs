using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace SilverMoon.Infrastructure.Excel;

/// <summary>Excel stores a date as a number; only the cell's number format says that it is one.</summary>
internal static partial class XlsxDateStyles
{
    private static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    public static IReadOnlySet<int> Read(XElement? styles)
    {
        var custom = (styles?.Element(Main + "numFmts")?.Elements(Main + "numFmt") ?? [])
            .Where(f => IsDateCode((string?)f.Attribute("formatCode") ?? ""))
            .Select(f => (int?)f.Attribute("numFmtId"))
            .ToHashSet();

        return (styles?.Element(Main + "cellXfs")?.Elements(Main + "xf") ?? [])
            .Select((format, index) => (Format: (int?)format.Attribute("numFmtId"), Index: index))
            .Where(f => IsBuiltInDate(f.Format) || custom.Contains(f.Format))
            .Select(f => f.Index)
            .ToHashSet();
    }

    private static bool IsBuiltInDate(int? format)
    {
        return format is (>= 14 and <= 22) or (>= 27 and <= 36) or (>= 45 and <= 47) or (>= 50 and <= 58);
    }

    private static bool IsDateCode(string code)
    {
        return DateLetters().IsMatch(Literals().Replace(code, ""));
    }

    [GeneratedRegex("""
                    "[^"]*"|\\.|\[[^\]]*\]|General
                    """, RegexOptions.IgnoreCase)]
    private static partial Regex Literals();

    [GeneratedRegex("[yd]", RegexOptions.IgnoreCase)]
    private static partial Regex DateLetters();
}
