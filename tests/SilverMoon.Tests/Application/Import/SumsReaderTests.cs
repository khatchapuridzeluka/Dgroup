using SilverMoon.Application.Import;

namespace SilverMoon.Tests.Application.Import;

public class SumsReaderTests
{
    [Fact]
    public void ADebtLoweredByTwoAmounts_KeepsBoth()
    {
        var sheet = new SheetBuilder("Sheet2")
            .Set("H8", "საერთო").Set("I8", 1_660).Set("H10", "400ევრო").Set("I10", 1_120).Set("H11", "ეკას").Set("I11", 250)
            .Set("H13", "ვალის მოკლება").Set("J13", 870).Set("H15", "დარჩა").Set("I15", 790)
            .Build();

        var calculation = Assert.Single(SumsReader.Read(sheet));

        Assert.Equal("ვალის მოკლება", calculation.Name);
        Assert.Equal([("საერთო", 1_660m), ("400ევრო", -1_120m), ("ეკას", 250m)], calculation.Lines.Select(l => (l.Name, l.Amount)));
        Assert.Equal(790, calculation.Lines.Sum(l => l.Amount));
    }
}
