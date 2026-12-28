using SilverMoon.Application.Contracts;
using SilverMoon.Application.Import;
using SilverMoon.Domain.Common;
using SilverMoon.Infrastructure.Excel;

namespace SilverMoon.Tests.Application.Import;

/// <summary>
/// Reads the company's own workbook from the data folder, which is not in the repository; without it these tests are skipped.
/// They hold for the workbook of November 2026: after newer rows are added to it, the totals here have to follow.
/// </summary>
public class RealWorkbookTests
{
    private static readonly Lazy<ImportedWorkbook?> Workbook = new(Read);

    [Fact]
    public void EveryTotalOfTheWorkbook_IsReachedOrExplained()
    {
        var workbook = WorkbookOrSkip();

        Assert.Equal(Enum.GetValues<ImportCheckKind>(), workbook.Checks.Select(c => c.Kind).Order());
        Assert.All(workbook.Checks, check => Assert.True(check.IsExplained, $"{check.Kind}: {check.Workbook} and {check.Imported}"));
    }

    [Fact]
    public void NoMoneyFromABuyer_IsLeftWithoutItsPayment()
    {
        Assert.DoesNotContain(WorkbookOrSkip().Notes, n => n.Kind == ImportNoteKind.BuyerPaymentNotFound);
    }

    [Fact]
    public void Expenses_AddUpToWhatTheJournalHas_WithoutTheBuyersMoney()
    {
        var workbook = WorkbookOrSkip();

        Assert.Equal(3_459_645.35m, workbook.Expenses.Where(e => e.Currency == Currency.GEL).Sum(e => e.Amount));
        Assert.Equal(511_509m, workbook.Expenses.Where(e => e.Currency == Currency.USD).Sum(e => e.Amount));
    }

    private static ImportedWorkbook WorkbookOrSkip()
    {
        Assert.SkipWhen(Workbook.Value is null, "There is no workbook in the data folder.");
        return Workbook.Value!;
    }

    private static ImportedWorkbook? Read()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "SilverMoon.sln")))
        {
            folder = folder.Parent;
        }

        var data = folder is null ? null : Path.Combine(folder.FullName, "data");
        var file = Directory.Exists(data) ? Directory.EnumerateFiles(data, "*.xlsx").FirstOrDefault(f => !Path.GetFileName(f).StartsWith('~')) : null;
        if (file is null)
        {
            return null;
        }

        using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        return WorkbookParser.Parse(new XlsxReader().Read(stream));
    }
}
