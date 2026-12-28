using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using SilverMoon.Application.Interfaces;
using SilverMoon.Application.Models;

namespace SilverMoon.Infrastructure.Excel;

/// <summary>Writes an .xlsx file with nothing but the framework. The parts are the few every workbook needs.</summary>
public class XlsxWriter : IWorkbookWriter
{
    private const string Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string Relationships = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private const string PackageRelationships = "http://schemas.openxmlformats.org/package/2006/relationships";
    private const int TitleStyle = 1;
    private const int TotalStyle = 5;

    private const string Styles = $"""
        <styleSheet xmlns="{Main}">
          <numFmts count="2"><numFmt numFmtId="164" formatCode="dd\.mm\.yyyy"/><numFmt numFmtId="165" formatCode="#,##0.00"/></numFmts>
          <fonts count="2"><font><sz val="11"/><name val="Calibri"/></font><font><b/><sz val="11"/><name val="Calibri"/></font></fonts>
          <fills count="3"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill><fill><patternFill patternType="solid"><fgColor rgb="FFE9F2FF"/></patternFill></fill></fills>
          <borders count="2"><border><left/><right/><top/><bottom/><diagonal/></border><border><left/><right/><top/><bottom style="thin"><color rgb="FF8590A2"/></bottom><diagonal/></border></borders>
          <cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>
          <cellXfs count="6">
            <xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/>
            <xf numFmtId="0" fontId="1" fillId="2" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1"/>
            <xf numFmtId="1" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/>
            <xf numFmtId="165" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/>
            <xf numFmtId="164" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/>
            <xf numFmtId="165" fontId="1" fillId="0" borderId="0" xfId="0" applyNumberFormat="1" applyFont="1"/>
          </cellXfs>
          <cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles>
        </styleSheet>
        """;

    private static readonly XmlWriterSettings Settings = new() { Encoding = new UTF8Encoding(false) };

    public byte[] Write(IReadOnlyList<ExportSheet> sheets)
    {
        using var file = new MemoryStream();
        using (var zip = new ZipArchive(file, ZipArchiveMode.Create, leaveOpen: true))
        {
            Add(zip, "[Content_Types].xml", xml => ContentTypes(xml, sheets.Count));
            Add(zip, "_rels/.rels", xml => Links(xml, [("rId1", "officeDocument", "xl/workbook.xml")]));
            Add(zip, "xl/workbook.xml", xml => Workbook(xml, sheets));
            Add(zip, "xl/_rels/workbook.xml.rels", xml => Links(xml, sheets
                .Select((_, index) => ($"rId{index + 1}", "worksheet", $"worksheets/sheet{index + 1}.xml"))
                .Append(($"rId{sheets.Count + 1}", "styles", "styles.xml"))));
            Add(zip, "xl/styles.xml", xml => xml.WriteRaw(Styles));
            for (var i = 0; i < sheets.Count; i++)
            {
                var sheet = sheets[i];
                Add(zip, $"xl/worksheets/sheet{i + 1}.xml", xml => Sheet(xml, sheet));
            }
        }

        return file.ToArray();
    }

    private static void Add(ZipArchive zip, string name, Action<XmlWriter> write)
    {
        using var stream = zip.CreateEntry(name, CompressionLevel.Fastest).Open();
        using var xml = XmlWriter.Create(stream, Settings);
        xml.WriteStartDocument(true);
        write(xml);
    }

    private static void ContentTypes(XmlWriter xml, int sheets)
    {
        xml.WriteStartElement("Types", "http://schemas.openxmlformats.org/package/2006/content-types");
        Default("rels", "application/vnd.openxmlformats-package.relationships+xml");
        Default("xml", "application/xml");
        Override("/xl/workbook.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml");
        Override("/xl/styles.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml");
        for (var i = 1; i <= sheets; i++)
        {
            Override($"/xl/worksheets/sheet{i}.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml");
        }

        xml.WriteEndElement();

        void Default(string extension, string type)
        {
            xml.WriteStartElement("Default");
            xml.WriteAttributeString("Extension", extension);
            xml.WriteAttributeString("ContentType", type);
            xml.WriteEndElement();
        }

        void Override(string part, string type)
        {
            xml.WriteStartElement("Override");
            xml.WriteAttributeString("PartName", part);
            xml.WriteAttributeString("ContentType", type);
            xml.WriteEndElement();
        }
    }

    private static void Links(XmlWriter xml, IEnumerable<(string Id, string Type, string Target)> links)
    {
        xml.WriteStartElement("Relationships", PackageRelationships);
        foreach (var (id, type, target) in links)
        {
            xml.WriteStartElement("Relationship");
            xml.WriteAttributeString("Id", id);
            xml.WriteAttributeString("Type", $"{Relationships}/{type}");
            xml.WriteAttributeString("Target", target);
            xml.WriteEndElement();
        }

        xml.WriteEndElement();
    }

    private static void Workbook(XmlWriter xml, IReadOnlyList<ExportSheet> sheets)
    {
        xml.WriteStartElement("workbook", Main);
        xml.WriteAttributeString("xmlns", "r", null, Relationships);
        xml.WriteStartElement("sheets", Main);
        for (var i = 0; i < sheets.Count; i++)
        {
            xml.WriteStartElement("sheet", Main);
            xml.WriteAttributeString("name", sheets[i].Name);
            xml.WriteAttributeString("sheetId", Number(i + 1));
            xml.WriteAttributeString("id", Relationships, $"rId{i + 1}");
            xml.WriteEndElement();
        }

        xml.WriteEndElement();
        xml.WriteStartElement("calcPr", Main);
        xml.WriteAttributeString("calcId", "191029");
        xml.WriteAttributeString("fullCalcOnLoad", "1");
        xml.WriteEndElement();
        xml.WriteEndElement();
    }

    private static void Sheet(XmlWriter xml, ExportSheet sheet)
    {
        var lastRow = sheet.Rows.Count + 1;
        xml.WriteStartElement("worksheet", Main);
        xml.WriteRaw("""<sheetViews><sheetView workbookViewId="0"><pane ySplit="1" topLeftCell="A2" activePane="bottomLeft" state="frozen"/></sheetView></sheetViews>""");
        xml.WriteStartElement("cols", Main);
        for (var i = 0; i < sheet.Columns.Count; i++)
        {
            xml.WriteStartElement("col", Main);
            xml.WriteAttributeString("min", Number(i + 1));
            xml.WriteAttributeString("max", Number(i + 1));
            xml.WriteAttributeString("width", Number(sheet.Columns[i].Width));
            xml.WriteAttributeString("customWidth", "1");
            xml.WriteEndElement();
        }

        xml.WriteEndElement();
        xml.WriteStartElement("sheetData", Main);
        StartRow(xml, 1);
        for (var i = 0; i < sheet.Columns.Count; i++)
        {
            Cell(xml, 1, i, sheet.Columns[i].Title, TitleStyle);
        }

        xml.WriteEndElement();
        for (var r = 0; r < sheet.Rows.Count; r++)
        {
            StartRow(xml, r + 2);
            for (var i = 0; i < sheet.Columns.Count; i++)
            {
                Cell(xml, r + 2, i, sheet.Rows[r][i], Style(sheet.Columns[i].Format));
            }

            xml.WriteEndElement();
        }

        if (sheet.Rows.Count > 0 && sheet.Columns.Any(c => c.HasTotal))
        {
            Totals(xml, sheet, lastRow);
        }

        xml.WriteEndElement();
        if (sheet.Rows.Count > 0)
        {
            xml.WriteStartElement("autoFilter", Main);
            xml.WriteAttributeString("ref", $"A1:{Letter(sheet.Columns.Count - 1)}{lastRow}");
            xml.WriteEndElement();
        }

        xml.WriteEndElement();
    }

    /// <summary>An empty row keeps the totals out of the filtered list; SUBTOTAL(109) adds up only the rows the filter shows.</summary>
    private static void Totals(XmlWriter xml, ExportSheet sheet, int lastRow)
    {
        var row = lastRow + 2;
        StartRow(xml, row);
        for (var i = 0; i < sheet.Columns.Count; i++)
        {
            if (!sheet.Columns[i].HasTotal)
            {
                continue;
            }

            var column = i;
            xml.WriteStartElement("c", Main);
            xml.WriteAttributeString("r", $"{Letter(i)}{row}");
            xml.WriteAttributeString("s", Number(TotalStyle));
            xml.WriteElementString("f", Main, $"SUBTOTAL(109,{Letter(i)}2:{Letter(i)}{lastRow})");
            xml.WriteElementString("v", Main, Number(sheet.Rows.Sum(r => Amount(r[column]))));
            xml.WriteEndElement();
        }

        xml.WriteEndElement();
    }

    private static void StartRow(XmlWriter xml, int row)
    {
        xml.WriteStartElement("row", Main);
        xml.WriteAttributeString("r", Number(row));
    }

    private static void Cell(XmlWriter xml, int row, int column, object? value, int style)
    {
        if (value is null)
        {
            return;
        }

        xml.WriteStartElement("c", Main);
        xml.WriteAttributeString("r", $"{Letter(column)}{row}");
        xml.WriteAttributeString("s", Number(style));
        switch (value)
        {
            case string text:
                xml.WriteAttributeString("t", "inlineStr");
                xml.WriteStartElement("is", Main);
                xml.WriteStartElement("t", Main);
                xml.WriteAttributeString("xml", "space", null, "preserve");
                xml.WriteString(WithoutControlCharacters(text));
                xml.WriteEndElement();
                xml.WriteEndElement();
                break;
            case DateOnly date:
                xml.WriteElementString("v", Main, Number((decimal)date.ToDateTime(TimeOnly.MinValue).ToOADate()));
                break;
            default:
                xml.WriteElementString("v", Main, Number(Amount(value)));
                break;
        }

        xml.WriteEndElement();
    }

    private static decimal Amount(object? value)
    {
        return Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    }

    private static int Style(ExportFormat format)
    {
        return format switch
        {
            ExportFormat.Whole => 2,
            ExportFormat.Amount => 3,
            ExportFormat.Date => 4,
            _ => 0,
        };
    }

    private static string WithoutControlCharacters(string text)
    {
        return text.All(XmlConvert.IsXmlChar) ? text : string.Concat(text.Where(XmlConvert.IsXmlChar));
    }

    private static string Letter(int column)
    {
        return column < 26 ? ((char)('A' + column)).ToString() : Letter(column / 26 - 1) + (char)('A' + column % 26);
    }

    private static string Number(decimal value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }
}
