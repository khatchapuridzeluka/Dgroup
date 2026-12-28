using SilverMoon.Application.Import;
using SilverMoon.Domain.Common;

namespace SilverMoon.Tests.Application.Import;

public class PastedRowsTests
{
    [Fact]
    public void WholeRows_AreReadLikeTheJournal()
    {
        var rows = PastedRows.Read(
            "07.12.2026\t\tფანერა\t10 ფურცელი\t1,500.50\t\t\t\t\t\t\tთორნიკე\r\n"
            + "\t\tვიტრაჟები\t\t\t4 000\r\n"
            + "\t\tნოტარიუსი\t\t\t\t\t231\r\n").Rows;

        Assert.Equal([1_500.50m, 4_000m, 231m], rows.Select(r => r.Amount));
        Assert.Equal([(Currency.GEL, true), (Currency.USD, true), (Currency.GEL, false)], rows.Select(r => (r.Currency, r.IsConstruction)));
        Assert.All(rows, r => Assert.Equal(new DateOnly(2026, 12, 7), r.Date));
        Assert.Equal(("10 ფურცელი", "თორნიკე"), (rows[0].Supplier, rows[0].Note));
    }

    [Fact]
    public void OnlyNamesAndAmounts_AreEnough()
    {
        var rows = PastedRows.Read("ფანერა\t1500\nცემენტი\t200,5").Rows;

        Assert.Equal([("ფანერა", 1_500m), ("ცემენტი", 200.5m)], rows.Select(r => (r.Name, r.Amount)));
        Assert.All(rows, r => Assert.Null(r.Date));
    }

    [Fact]
    public void TitlesAndEmptyRows_AreLeftOut()
    {
        var pasted = PastedRows.Read("თარიღი\tმასალის დასახელება\tკომპანია\tგასავალი\n\t\t\t\n07.12.2026\tფანერა\tტუხა\t100\n");

        Assert.Equal(("ფანერა", 3), (Assert.Single(pasted.Rows).Name, pasted.Rows[0].Row));
        Assert.Empty(pasted.RowsWithoutName);
    }

    [Fact]
    public void ARowWithAnAmountButNoName_IsLeftOutAndNamed()
    {
        var pasted = PastedRows.Read("07.12.2026\tფანერა\tტუხა\t100\n08.12.2026\t\t\t\n\tცემენტი\t\t50\n\t\t\t150\n");

        Assert.Equal(["ფანერა", "ცემენტი"], pasted.Rows.Select(r => r.Name));
        Assert.Equal(new DateOnly(2026, 12, 8), pasted.Rows[1].Date);
        Assert.Equal([4], pasted.RowsWithoutName);
    }

    [Fact]
    public void ACellWithALineBreak_StaysOneCell()
    {
        var rows = PastedRows.Read("ფანერა\t\"10 ფურცელი\nდიდი\"\t100").Rows;

        Assert.Equal("10 ფურცელი დიდი", Assert.Single(rows).Supplier);
    }

    [Fact]
    public void NothingUseful_GivesNoRows()
    {
        Assert.Empty(PastedRows.Read("").Rows);
        Assert.Empty(PastedRows.Read("12\t13\n14\t15").Rows);
    }

    [Theory]
    [InlineData("1,500.50", 1500.50)]
    [InlineData("1.500,50", 1500.50)]
    [InlineData("1 500,5 ₾", 1500.5)]
    [InlineData("1,500", 1500)]
    [InlineData("1,50", 1.5)]
    [InlineData("$12,345,678", 12345678)]
    [InlineData("-610", -610)]
    public void Amounts_AreReadInEveryNotation(string text, decimal expected)
    {
        Assert.Equal(expected, AmountText.Read(text));
    }

    [Theory]
    [InlineData("ფანერა")]
    [InlineData("10 ფურცელი")]
    [InlineData("")]
    public void ATextThatIsNoAmount_IsNotRead(string text)
    {
        Assert.Null(AmountText.Read(text));
    }
}
