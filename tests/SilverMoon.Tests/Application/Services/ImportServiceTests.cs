using SilverMoon.Application.Contracts;
using SilverMoon.Application.Exceptions;
using SilverMoon.Application.Interfaces;
using SilverMoon.Application.Models;
using SilverMoon.Application.Services;
using SilverMoon.Domain.Activity;
using SilverMoon.Domain.Expenses;
using SilverMoon.Domain.Projects;
using SilverMoon.Domain.Sales;
using SilverMoon.Tests.Application.Fakes;
using SilverMoon.Tests.Application.Import;

namespace SilverMoon.Tests.Application.Services;

public class ImportServiceTests
{
    private readonly FakeImportStore _store = new();
    private readonly ImportService _service;

    public ImportServiceTests()
    {
        _service = new ImportService(new SampleReader(), _store, new FakeCurrentUser(), new FakeTimeProvider());
    }

    [Fact]
    public void Preview_SavesNothing_AndCountsEverything()
    {
        var preview = _service.Preview(Stream.Null);

        Assert.Equal("მესხის 19", preview.Name);
        Assert.Equal((5, 2, 4, 6), (preview.Counts.Apartments, preview.Counts.Commercial, preview.Counts.Parking, preview.Counts.Deals));
        Assert.Equal(preview.Sales - preview.Paid, preview.Remaining);
        Assert.Empty(_store.Records);
    }

    [Fact]
    public async Task Import_SavesOneProject_WithEverythingInIt_AndOneLineOfHistory()
    {
        var project = await ImportAsync("მესხის 19", 2.65m);

        Assert.Equal(project.Id, Assert.Single(_store.Records.OfType<Project>()).Id);
        Assert.All(_store.Records, r => Assert.Equal(project.Id, r.ProjectId));
        Assert.Equal(DefaultCategories.All.Count, _store.Records.OfType<ExpenseCategory>().Count());
        Assert.Equal(_store.Records.Count, _store.Records.Select(r => r.Id).Distinct().Count());
        Assert.Equal((ActivityAction.Imported, "მესხი.xlsx", "ლუკა"), (_store.Entry!.Action, _store.Entry.Title, _store.Entry.By));
    }

    [Fact]
    public async Task Import_KeepsTheOrderOfTheRows()
    {
        await ImportAsync("მესხის 19", 2.65m);

        var sources = _store.Records.OfType<Expense>().OrderBy(e => e.Id).Select(e => int.Parse(e.Source!.Split('!')[1])).ToList();

        Assert.Equal(sources.Order(), sources);
    }

    [Fact]
    public async Task Import_LinksPaymentsToTheirDeals()
    {
        await ImportAsync("მესხის 19", 2.65m);

        var deal = _store.Records.OfType<Deal>().Single(d => d.BuyerName == "ანა ბერიძე");

        Assert.Equal([1_000m, 39_000m], _store.Records.OfType<Payment>().Where(p => p.DealId == deal.Id).OrderBy(p => p.Id).Select(p => p.Amount));
    }

    [Theory]
    [InlineData("", 2.7, ErrorCode.NameRequired)]
    [InlineData("მესხის 19", 0, ErrorCode.RateInvalid)]
    public async Task Import_NeedsANameAndARate(string name, decimal rate, ErrorCode expected)
    {
        var refused = await Assert.ThrowsAsync<InvalidRequestException>(() => ImportAsync(name, rate));

        Assert.Equal(expected, refused.Code);
        Assert.Empty(_store.Records);
    }

    private Task<ProjectResponse> ImportAsync(string name, decimal rate)
    {
        return _service.ImportAsync(
            Stream.Null, "მესხი.xlsx", new ImportRequest { Name = name, UsdRate = rate }, TestContext.Current.CancellationToken);
    }

    private class SampleReader : IWorkbookReader
    {
        public Workbook Read(Stream file)
        {
            return SampleWorkbook.Create();
        }
    }
}
