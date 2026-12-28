using System.Globalization;
using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;
using SilverMoon.Application.Exceptions;
using SilverMoon.Application.Interfaces;
using SilverMoon.Application.Models;

namespace SilverMoon.Infrastructure.Excel;

/// <summary>Reads the values of an .xlsx file, which is a zip of XML parts, with nothing but the framework.</summary>
public class XlsxReader : IWorkbookReader
{
    private const long MaxPartSize = 100 * 1024 * 1024;
    private const double DaysFrom1900To1904 = 1462;

    private static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace Relationships = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    private static readonly XmlReaderSettings Settings = new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        IgnoreComments = true,
        MaxCharactersInDocument = MaxPartSize,
    };

    public Workbook Read(Stream file)
    {
        try
        {
            using var zip = new ZipArchive(file, ZipArchiveMode.Read, leaveOpen: true);
            return Read(zip);
        }
        catch (Exception ex) when (ex is InvalidDataException or XmlException or FormatException or OverflowException
                                       or NotSupportedException or ArgumentException)
        {
            throw new InvalidRequestException(ErrorCode.FileUnreadable, "The file is not an Excel workbook (.xlsx).");
        }
    }

    private static Workbook Read(ZipArchive zip)
    {
        var workbook = Part(zip, "xl/workbook.xml") ?? throw new InvalidDataException("No workbook part.");
        var targets = (Part(zip, "xl/_rels/workbook.xml.rels")?.Elements() ?? [])
            .ToDictionary(r => (string?)r.Attribute("Id") ?? "", r => (string?)r.Attribute("Target") ?? "");
        var strings = (Part(zip, "xl/sharedStrings.xml")?.Elements(Main + "si") ?? []).Select(TextOf).ToList();
        var dateStyles = XlsxDateStyles.Read(Part(zip, "xl/styles.xml"));
        var from1904 = (string?)workbook.Element(Main + "workbookPr")?.Attribute("date1904") is "1" or "true";

        var sheets = new List<WorkbookSheet>();
        foreach (var sheet in workbook.Element(Main + "sheets")?.Elements(Main + "sheet") ?? [])
        {
            var target = targets.GetValueOrDefault((string?)sheet.Attribute(Relationships + "id") ?? "");
            var entry = target is null ? null : zip.GetEntry(target.StartsWith('/') ? target[1..] : $"xl/{target}");
            if (entry is not null)
            {
                sheets.Add(new WorkbookSheet((string?)sheet.Attribute("name") ?? "", Cells(entry, strings, dateStyles, from1904)));
            }
        }

        return new Workbook { Sheets = sheets };
    }

    private static Dictionary<(int Row, int Column), WorkbookCell> Cells(
        ZipArchiveEntry entry, IReadOnlyList<string> strings, IReadOnlySet<int> dateStyles, bool from1904)
    {
        var cells = new Dictionary<(int Row, int Column), WorkbookCell>();
        var row = 0;
        var column = 0;
        using var stream = Open(entry);
        using var reader = XmlReader.Create(stream, Settings);
        reader.MoveToContent();
        while (!reader.EOF)
        {
            if (reader.NodeType == XmlNodeType.Element && reader.LocalName == "row")
            {
                row = int.TryParse(reader.GetAttribute("r"), CultureInfo.InvariantCulture, out var number) ? number : row + 1;
                column = 0;
            }

            if (reader.NodeType == XmlNodeType.Element && reader.LocalName == "c")
            {
                var element = (XElement)XNode.ReadFrom(reader);
                column = ColumnOf((string?)element.Attribute("r")) ?? column + 1;
                if (Value(element, strings, dateStyles, from1904) is { } cell)
                {
                    cells[(row, column)] = cell;
                }

                continue;
            }

            reader.Read();
        }

        return cells;
    }

    private static WorkbookCell? Value(XElement cell, IReadOnlyList<string> strings, IReadOnlySet<int> dateStyles, bool from1904)
    {
        var value = (string?)cell.Element(Main + "v");
        switch ((string?)cell.Attribute("t"))
        {
            case "s":
                return int.TryParse(value, CultureInfo.InvariantCulture, out var index) && index >= 0 && index < strings.Count
                    ? OfText(strings[index])
                    : null;
            case "inlineStr":
                return cell.Element(Main + "is") is { } inline ? OfText(TextOf(inline)) : null;
            case "str":
                return OfText(value);
            case "b" or "e":
                return null;
        }

        if (!decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
        {
            return null;
        }

        var isDate = int.TryParse((string?)cell.Attribute("s"), CultureInfo.InvariantCulture, out var style) && dateStyles.Contains(style);
        return isDate && number is >= 1 and < 2_000_000
            ? new WorkbookCell { Date = DateOnly.FromDateTime(DateTime.FromOADate((double)number + (from1904 ? DaysFrom1900To1904 : 0))) }
            : new WorkbookCell { Number = number };
    }

    private static WorkbookCell? OfText(string? text)
    {
        return string.IsNullOrWhiteSpace(text) ? null : new WorkbookCell { Text = text };
    }

    private static string TextOf(XElement item)
    {
        return string.Concat(item.Descendants(Main + "t").Where(t => t.Parent?.Name != Main + "rPh").Select(t => t.Value));
    }

    private static int? ColumnOf(string? reference)
    {
        var column = 0;
        foreach (var letter in (reference ?? "").TakeWhile(char.IsAsciiLetterUpper))
        {
            column = checked(column * 26 + letter - 'A' + 1);
        }

        return column == 0 ? null : column;
    }

    private static XElement? Part(ZipArchive zip, string name)
    {
        if (zip.GetEntry(name) is not { } entry)
        {
            return null;
        }

        using var stream = Open(entry);
        using var reader = XmlReader.Create(stream, Settings);
        return XElement.Load(reader);
    }

    private static Stream Open(ZipArchiveEntry entry)
    {
        return entry.Length > MaxPartSize ? throw new InvalidDataException("A part is too large.") : entry.Open();
    }
}
