using SilverMoon.Application.Contracts;
using SilverMoon.Application.Exceptions;
using SilverMoon.Application.Services;
using SilverMoon.Domain.Sales;
using SilverMoon.Tests.Application.Fakes;

namespace SilverMoon.Tests.Application.Services;

public class UnitServiceTests
{
    private readonly FakeData _data = new();
    private readonly UnitService _service;

    public UnitServiceTests()
    {
        _service = new UnitService(new FakeUnitStore(_data), new FakeDealStore(_data), new FakeProjectStore(_data));
    }

    private Guid ProjectId => _data.Project.Id;

    [Fact]
    public async Task Status_FollowsFromTheDeal()
    {
        _data.AddUnit(1);
        _data.AddDeal(_data.AddUnit(2), "მარინა", 42_000, DealKind.Sale, 10_500);
        _data.AddDeal(_data.AddUnit(3), "თორნიკე", 0, DealKind.Barter);
        _data.AddDeal(_data.AddUnit(4), "გიგა", 0, DealKind.Reservation);

        var list = await _service.GetAllAsync(ProjectId, TestContext.Current.CancellationToken);

        Assert.Equal([UnitStatus.Free, UnitStatus.Sold, UnitStatus.Barter, UnitStatus.Reserved], list.Units.Select(u => u.Status));
        Assert.Equal(25, list.Units[1].PaidPercent);
        Assert.Equal(31_500, list.Units[1].Remaining);
    }

    [Fact]
    public async Task Summary_CountsMoneyOfSoldAndFreeUnitsApart()
    {
        _data.AddUnit(1, area: 50, price: 40_000);
        _data.AddDeal(_data.AddUnit(2, area: 100, price: 70_000), "მარინა", 80_000);

        var type = Assert.Single((await _service.GetAllAsync(ProjectId, TestContext.Current.CancellationToken)).Types);

        Assert.Equal(80_000, type.SoldValue);
        Assert.Equal(40_000, type.FreeValue);
        Assert.Equal(800, type.AveragePerM2);
        Assert.Equal(150, type.Area);
    }

    [Fact]
    public async Task Analytics_GroupsOneTypeByFloorAndSize()
    {
        _data.AddDeal(_data.AddUnit(1, area: 40, floor: 2), "მარინა", 32_000, DealKind.Sale, 12_000);
        _data.AddUnit(2, area: 50, price: 45_000, floor: 2);
        _data.AddDeal(_data.AddUnit(3, area: 100, floor: 3), "გიგა", 70_000);
        _data.AddDeal(_data.AddUnit(4, area: 120, price: null, floor: 3), "თორნიკე", 0, DealKind.Barter);
        _data.AddUnit(1, price: 2_000, type: UnitType.Parking);

        var analytics = await _service.GetAnalyticsAsync(ProjectId, UnitType.Apartment, TestContext.Current.CancellationToken);

        Assert.Equal((12_000m, 90_000m, 45_000m), (analytics.Received, analytics.Remaining, analytics.FreeValue));
        Assert.Equal((700m, 800m), (analytics.LowestSoldPerM2!.Value, analytics.HighestSoldPerM2!.Value));
        Assert.Equal((728.57m, 900m), (analytics.All.SoldPerM2!.Value, analytics.All.FreePerM2!.Value));
        Assert.Equal([3, 2], analytics.Floors.Select(f => f.Floor!.Value));
        Assert.Equal([(null, 50, 1), (50, 60, 1), (100, null, 2)],
            analytics.Sizes.Select(s => (s.FromArea, s.ToArea, s.Sold + s.Free + s.Barter)));
    }

    [Fact]
    public async Task Add_RefusesANumberThatExists_ButOnlyForTheSameType()
    {
        _data.AddUnit(1);

        var refused = await Assert.ThrowsAsync<InvalidRequestException>(
            () => _service.AddAsync(ProjectId, Request(1, UnitType.Apartment), TestContext.Current.CancellationToken));
        await _service.AddAsync(ProjectId, Request(1, UnitType.Parking), TestContext.Current.CancellationToken);

        Assert.Equal(ErrorCode.UnitNumberTaken, refused.Code);
        Assert.Equal(2, _data.Units.Count);
    }

    [Fact]
    public async Task Delete_RefusesAUnitWithADeal()
    {
        var unit = _data.AddUnit(1);
        _data.AddDeal(unit, "მარინა", 42_000);

        var refused = await Assert.ThrowsAsync<InvalidRequestException>(() => _service.DeleteAsync(unit.Id, TestContext.Current.CancellationToken));

        Assert.Equal(ErrorCode.UnitHasDeal, refused.Code);
        Assert.False(unit.IsDeleted);
    }

    [Fact]
    public async Task Reprice_ChangesOnlyFreeUnits_AndAPreviewChangesNothing()
    {
        var free = _data.AddUnit(1, area: 50, price: 40_000);
        var sold = _data.AddUnit(2, area: 50, price: 40_000);
        var upstairs = _data.AddUnit(3, area: 50, price: 40_000, floor: 3);
        _data.AddDeal(sold, "მარინა", 40_000);
        var request = new RepriceRequest { Type = UnitType.Apartment, Floor = 2, PricePerM2 = 900, Preview = true };

        var preview = await _service.RepriceAsync(ProjectId, request, TestContext.Current.CancellationToken);
        Assert.Equal((1, 40_000m, 45_000m), (preview.Count, preview.ValueBefore, preview.ValueAfter));
        Assert.Equal(40_000, free.Price);

        await _service.RepriceAsync(ProjectId, request with { Preview = false }, TestContext.Current.CancellationToken);
        Assert.Equal([45_000m, 40_000m, 40_000m], new[] { free, sold, upstairs }.Select(u => u.Price!.Value));
    }

    private static UnitRequest Request(int number, UnitType type)
    {
        return new UnitRequest { Type = type, Number = number, Area = 50, Price = 40_000 };
    }
}
