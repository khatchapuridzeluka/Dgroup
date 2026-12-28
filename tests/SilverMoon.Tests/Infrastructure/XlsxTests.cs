using System.Text;
using SilverMoon.Application.Exceptions;
using SilverMoon.Application.Models;
using SilverMoon.Infrastructure.Excel;

namespace SilverMoon.Tests.Infrastructure;

public class XlsxTests
{
    [Fact]
    public void WhatIsWritten_IsReadBack()
    {
        var sheet = new ExportSheet
        {
            Name = "ხარჯები",
            Columns =
            [
                new ExportColumn { Title = "თარიღი", Width = 12, Format = ExportFormat.Date },
                new ExportColumn { Title = "დასახელება", Width = 30 },
                new ExportColumn { Title = "თანხა", Width = 14, Format = ExportFormat.Amount, HasTotal = true },
                new ExportColumn { Title = "ნომერი", Width = 9, Format = ExportFormat.Whole },
            ],
            Rows = [[new DateOnly(2026, 12, 7), "ფანერა <15> & \"დიდი\"", 1_500.50m, 1], [null, "  ბეტონი", -20m, null]],
        };

        var read = Assert.Single(Read(new XlsxWriter().Write([sheet])).Sheets);

        Assert.Equal("ხარჯები", read.Name);
        Assert.Equal("დასახელება", read.Words('B', 1));
        Assert.Equal(new DateOnly(2026, 12, 7), read.Date('A', 2));
        Assert.Equal("ფანერა <15> & \"დიდი\"", read.Words('B', 2));
        Assert.Equal([1_500.50m, -20m], new[] { read.Number('C', 2)!.Value, read.Number('C', 3)!.Value });
        Assert.Equal(1, read.Number('D', 2));
        Assert.Null(read.Text('D', 3));
    }

    [Fact]
    public void Totals_StandApartFromTheRows()
    {
        var sheet = new ExportSheet
        {
            Name = "ხარჯები",
            Columns = [new ExportColumn { Title = "თანხა", Width = 14, Format = ExportFormat.Amount, HasTotal = true }],
            Rows = [[100m], [50.25m]],
        };

        var read = Read(new XlsxWriter().Write([sheet])).Sheets[0];

        Assert.Null(read.Number('A', 4));
        Assert.Equal(150.25m, read.Number('A', 5));
    }

    [Fact]
    public void SeveralSheets_KeepTheirOrder()
    {
        var sheets = new[] { "ა", "ბ", "გ" }
            .Select(name => new ExportSheet { Name = name, Columns = [new ExportColumn { Title = name, Width = 5 }], Rows = [] })
            .ToList();

        Assert.Equal(["ა", "ბ", "გ"], Read(new XlsxWriter().Write(sheets)).Sheets.Select(s => s.Words('A', 1)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("ეს ექსელი არ არის")]
    public void AnotherFile_IsRefused(string content)
    {
        var refused = Assert.Throws<InvalidRequestException>(() => Read(Encoding.UTF8.GetBytes(content)));

        Assert.Equal(ErrorCode.FileUnreadable, refused.Code);
    }

    [Fact]
    public void ATinyUpload_IsRefusedToo()
    {
        using var upload = new UploadStream("no Excel"u8.ToArray());

        var refused = Assert.Throws<InvalidRequestException>(() => new XlsxReader().Read(upload));

        Assert.Equal(ErrorCode.FileUnreadable, refused.Code);
    }

    private static Workbook Read(byte[] file)
    {
        using var stream = new MemoryStream(file);
        return new XlsxReader().Read(stream);
    }

    /// <summary>An uploaded file answers a wrong position with another exception than a file on the disk.</summary>
    private class UploadStream(byte[] content) : MemoryStream(content)
    {
        public override long Seek(long offset, SeekOrigin loc)
        {
            return offset < -Length ? throw new ArgumentOutOfRangeException(nameof(offset)) : base.Seek(offset, loc);
        }
    }
}
