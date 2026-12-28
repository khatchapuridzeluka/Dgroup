using SilverMoon.Application.Contracts;
using SilverMoon.Application.Exceptions;
using SilverMoon.Application.Services;
using SilverMoon.Domain.Activity;
using SilverMoon.Domain.Common;
using SilverMoon.Domain.Sales;
using SilverMoon.Tests.Application.Fakes;

namespace SilverMoon.Tests.Application.Services;

public class ActivityServiceTests
{
    private readonly FakeData _data = new();
    private readonly FakeActivityStore _activity = new();
    private readonly ActivityService _service;

    public ActivityServiceTests()
    {
        _service = new ActivityService(_activity, new FakeRecordStore(_data), new FakeUnitStore(_data), new FakeDealStore(_data),
            new FakeFundingStore(_data), new FakeExpenseCategoryStore(_data));
    }

    [Fact]
    public async Task Restore_BringsTheRecordBack()
    {
        var expense = _data.AddExpense("ფანერა", 100);
        expense.Delete();

        await RestoreAsync(expense);

        Assert.False(expense.IsDeleted);
    }

    [Fact]
    public async Task Restore_RefusesAUnit_WhenItsNumberIsUsedAgain()
    {
        var old = _data.AddUnit(1);
        old.Delete();
        _data.AddUnit(1);

        await RefusedAsync(old, ErrorCode.UnitNumberTaken);
    }

    [Fact]
    public async Task Restore_RefusesADeal_WhenTheUnitIsSoldAgain()
    {
        var unit = _data.AddUnit(1);
        var old = _data.AddDeal(unit, "მარინა", 40_000);
        old.Delete();
        _data.AddDeal(unit, "გიგა", 42_000);

        await RefusedAsync(old, ErrorCode.UnitHasDeal);
    }

    [Fact]
    public async Task Restore_RefusesAPayment_WhileItsDealIsDeleted()
    {
        var deal = _data.AddDeal(_data.AddUnit(1), "მარინა", 40_000, DealKind.Sale, 1_000);
        deal.Payments[0].Delete();
        deal.Delete();

        await RefusedAsync(deal.Payments[0], ErrorCode.ParentDeleted);
    }

    [Fact]
    public async Task Restore_MovesAnExpense_WhoseCategoryIsGone()
    {
        var expense = _data.AddExpense("ფანერა", 100, category: _data.Formwork);
        expense.Delete();
        _data.Formwork.Delete();

        await RestoreAsync(expense);

        Assert.Contains(_data.Categories, c => c.Id == expense.CategoryId && !c.IsDeleted);
    }

    [Fact]
    public async Task OnlyADeletionThatStillHolds_CanBeUndone()
    {
        var gone = _data.AddExpense("ფანერა", 100);
        var back = _data.AddExpense("ფიცარი", 100);
        gone.Delete();
        _activity.Entries.AddRange([Entry(gone, ActivityAction.Deleted), Entry(back, ActivityAction.Deleted), Entry(gone, ActivityAction.Updated)]);

        var page = await _service.GetAsync(_data.Project.Id, null, null, 1, 50, TestContext.Current.CancellationToken);

        Assert.Equal([true, false, false], page.Entries.Select(e => e.CanRestore));
    }

    private static ActivityEntry Entry(TrackedRecord record, ActivityAction action)
    {
        return new ActivityEntry(
            Guid.CreateVersion7(), record.ProjectId, DateTimeOffset.UnixEpoch, "ლუკა", action, record.RecordType, record.Id, record.Title, []);
    }

    private Task<ChangeSummary> RestoreAsync(TrackedRecord record)
    {
        return _service.RestoreAsync(
            new RestoreRequest { RecordType = record.RecordType, Ids = [record.Id] }, TestContext.Current.CancellationToken);
    }

    private async Task RefusedAsync(TrackedRecord record, ErrorCode expected)
    {
        var refused = await Assert.ThrowsAsync<InvalidRequestException>(() => RestoreAsync(record));

        Assert.Equal(expected, refused.Code);
        Assert.True(record.IsDeleted);
    }
}
