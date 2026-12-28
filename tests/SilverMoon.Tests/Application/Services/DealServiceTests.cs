using SilverMoon.Application.Contracts;
using SilverMoon.Application.Exceptions;
using SilverMoon.Application.Services;
using SilverMoon.Domain.Sales;
using SilverMoon.Tests.Application.Fakes;

namespace SilverMoon.Tests.Application.Services;

public class DealServiceTests
{
    private readonly FakeData _data = new();
    private readonly DealService _service;

    public DealServiceTests()
    {
        _service = new DealService(new FakeDealStore(_data), new FakeUnitStore(_data), new FakeProjectStore(_data));
    }

    [Fact]
    public async Task Analytics_SortsTheSalesByHowMuchIsPaid()
    {
        _data.AddDeal(_data.AddUnit(1), "მარინა", 40_000, DealKind.Sale, 30_000, 9_997);
        _data.AddDeal(_data.AddUnit(2), "გიგა", 40_000, DealKind.Sale, 30_000);
        _data.AddDeal(_data.AddUnit(3), "ნინო", 40_000, DealKind.Sale, 4_000);
        _data.AddDeal(_data.AddUnit(4), "ლევანი", 20_000);
        _data.AddDeal(_data.AddUnit(5), "თორნიკე", 0, DealKind.Barter);

        var analytics = await _service.GetAnalyticsAsync(_data.Project.Id, TestContext.Current.CancellationToken);

        Assert.Equal([(100, 1), (75, 1), (0, 2)], analytics.Progress.Select(g => (g.FromPercent!.Value, g.Count)));
        Assert.Equal((4, 73_997m), (Assert.Single(analytics.Months).Count, analytics.Months[0].Amount));
        Assert.Equal((35_000m, 4), (analytics.AveragePrice!.Value, analytics.NotRegistered.Count));
    }

    [Fact]
    public async Task Add_SellsTheUnit_WithAFirstPayment()
    {
        var unit = _data.AddUnit(4);

        var deal = await _service.AddAsync(
            unit.Id, Sale() with { FirstPayment = new PaymentRequest { Amount = 8_000, Date = new DateOnly(2026, 12, 7) } },
            TestContext.Current.CancellationToken);

        Assert.Equal((8_000m, 32_000m, 20), (deal.Paid, deal.Remaining, deal.PaidPercent));
        Assert.Equal(unit.Number, deal.UnitNumber);
    }

    [Fact]
    public async Task Add_RefusesAUnitThatHasADeal_UntilTheDealIsDeleted()
    {
        var unit = _data.AddUnit(4);
        var first = await _service.AddAsync(unit.Id, Sale(), TestContext.Current.CancellationToken);

        var refused = await Assert.ThrowsAsync<InvalidRequestException>(
            () => _service.AddAsync(unit.Id, Sale(), TestContext.Current.CancellationToken));
        await _service.DeleteAsync(first.Id, TestContext.Current.CancellationToken);
        await _service.AddAsync(unit.Id, Sale(), TestContext.Current.CancellationToken);

        Assert.Equal(ErrorCode.UnitHasDeal, refused.Code);
        Assert.Equal(2, _data.Deals.Count);
    }

    [Fact]
    public async Task Add_NeedsAPriceForASale_ButNotForABarterOrAReservation()
    {
        var refused = await Assert.ThrowsAsync<InvalidRequestException>(
            () => _service.AddAsync(_data.AddUnit(1).Id, Sale() with { Price = 0 }, TestContext.Current.CancellationToken));
        await _service.AddAsync(
            _data.AddUnit(2).Id, Sale() with { Price = 0, Kind = DealKind.Barter }, TestContext.Current.CancellationToken);
        await _service.AddAsync(
            _data.AddUnit(3).Id, Sale() with { Price = 0, Kind = DealKind.Reservation }, TestContext.Current.CancellationToken);

        Assert.Equal(ErrorCode.PriceInvalid, refused.Code);
    }

    [Fact]
    public async Task Payments_ChangeTheDealsTotals()
    {
        var deal = _data.AddDeal(_data.AddUnit(4), "მარინა", 40_000, DealKind.Sale, 1_000);

        var added = await _service.AddPaymentAsync(deal.Id, new PaymentRequest { Amount = 3_000 }, TestContext.Current.CancellationToken);
        var payment = Assert.Single(added.Payments, p => p.Amount == 3_000);
        Assert.Equal(4_000, added.Paid);

        var changed = await _service.UpdatePaymentAsync(payment.Id, new PaymentRequest { Amount = 5_000 }, TestContext.Current.CancellationToken);
        Assert.Equal(6_000, changed.Paid);

        await _service.DeletePaymentAsync(payment.Id, TestContext.Current.CancellationToken);
        var list = await _service.GetAllAsync(_data.Project.Id, TestContext.Current.CancellationToken);
        Assert.Equal((1_000m, 39_000m), (list.Totals.Paid, list.Totals.Remaining));
    }

    [Fact]
    public async Task Totals_CountSalesOnly_NotReservationsAndBarter()
    {
        _data.AddDeal(_data.AddUnit(1), "მარინა", 40_000, DealKind.Sale, 40_000);
        _data.AddDeal(_data.AddUnit(2), "გიგა", 30_000, DealKind.Reservation);
        _data.AddDeal(_data.AddUnit(3), "თორნიკე", 0, DealKind.Barter);

        var totals = (await _service.GetAllAsync(_data.Project.Id, TestContext.Current.CancellationToken)).Totals;

        Assert.Equal((1, 1, 40_000m, 100), (totals.Sales, totals.FullyPaid, totals.Price, totals.PaidPercent));
    }

    private static DealRequest Sale()
    {
        return new DealRequest { Kind = DealKind.Sale, BuyerName = "მარინა", Price = 40_000, IsMortgage = false, IsRegistered = false };
    }
}
