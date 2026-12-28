using SilverMoon.Application.Import;

namespace SilverMoon.Tests.Application.Import;

public class JournalDatesTests
{
    [Theory]
    [InlineData("11.12.2025", "11.12.2025")]
    [InlineData("11,12.2026", "11.12.2025")]
    [InlineData("11.12'25", "11.12.2025")]
    [InlineData("9.11.12.2025", "11.12.2025")]
    [InlineData("11.12.2024", "11.12.2025")]
    public void ADate_IsReadFromTheOnesAroundIt(string written, string expected)
    {
        Assert.Equal(expected, Read("05.12.2025", "10.12.2025", written, "12.12.2025", "05.01.2026")[2]);
    }

    [Fact]
    public void LastYearsNumberInJanuary_IsCorrected()
    {
        Assert.Equal(["28.12.2025", "05.01.2026", "07.01.2026"], Read("28.12.2025", "05.01.2025", "07.01.2026"));
    }

    [Fact]
    public void ADateThatFitsNothing_IsReadAsTheOneBeforeIt()
    {
        Assert.Equal(["10.12.2025", "10.12.2025", "12.12.2025"], Read("10.12.2025", "31.02.2026", "12.12.2025"));
    }

    [Fact]
    public void ADayOrTwoOutOfOrder_IsLeftAlone()
    {
        Assert.Equal(["10.03.2026", "12.03.2026", "11.03.2026", "14.03.2026"], Read("10.03.2026", "12.03.2026", "11.03.2026", "14.03.2026"));
    }

    private static List<string> Read(params string[] written)
    {
        var sheet = new SheetBuilder("ანგარიში");
        for (var i = 0; i < written.Length; i++)
        {
            sheet.Row(i + 1, written[i], null, "ფანერა");
        }

        return JournalDates.Read(sheet.Build(), 1).Select(d => JournalDates.Text(d.Date)).ToList();
    }
}
