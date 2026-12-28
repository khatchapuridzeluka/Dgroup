using SilverMoon.Application.Contracts;
using SilverMoon.Application.Exceptions;
using SilverMoon.Application.Interfaces;
using SilverMoon.Application.Interfaces.Services;
using SilverMoon.Domain.Sales;

namespace SilverMoon.Application.Services;

public class DealService : IDealService
{
    private readonly IDealStore _deals;
    private readonly IUnitStore _units;
    private readonly IProjectStore _projects;

    public DealService(IDealStore deals, IUnitStore units, IProjectStore projects)
    {
        _deals = deals;
        _units = units;
        _projects = projects;
    }

    public async Task<DealListResponse> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var project = await _projects.GetAsync(projectId, cancellationToken);
        var deals = await _deals.GetAllAsync(projectId, cancellationToken);
        return new DealListResponse
        {
            Deals = deals.Select(DealFigures.One).ToList(),
            Totals = DealFigures.Totals(deals, project),
        };
    }

    public async Task<DealAnalyticsResponse> GetAnalyticsAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        await _projects.GetAsync(projectId, cancellationToken);
        return DealFigures.Analytics(await _deals.GetAllAsync(projectId, cancellationToken));
    }

    public async Task<DealResponse> AddAsync(Guid unitId, DealRequest request, CancellationToken cancellationToken = default)
    {
        Validate(request);
        var unit = await _units.FindAsync(unitId, cancellationToken) ?? throw new RecordNotFoundException($"Unit {unitId} does not exist.");
        if (await _deals.FindByUnitAsync(unitId, cancellationToken) is not null)
        {
            throw new InvalidRequestException(ErrorCode.UnitHasDeal, $"{unit.Title} already has a deal.");
        }

        var deal = new Deal(Guid.CreateVersion7(), unit.ProjectId, unitId, request.Kind, request.BuyerName, request.Phone,
            Checks.Cents(request.Price), request.SignedOn, request.IsMortgage, request.IsRegistered, request.Note);
        _deals.Add(deal);
        if (request.FirstPayment is { } first)
        {
            _deals.Add(CreatePayment(deal, first));
        }

        await _deals.SaveChangesAsync(cancellationToken);
        return await ReadAsync(deal.Id, cancellationToken);
    }

    public async Task<DealResponse> UpdateAsync(Guid id, DealRequest request, CancellationToken cancellationToken = default)
    {
        Validate(request);
        var deal = await FindAsync(id, cancellationToken);
        deal.Edit(request.Kind, request.BuyerName, request.Phone, Checks.Cents(request.Price), request.SignedOn, request.IsMortgage,
            request.IsRegistered, request.Note);
        await _deals.SaveChangesAsync(cancellationToken);
        return DealFigures.One(deal);
    }

    public async Task<DealResponse> UpdateAccountingAsync(
        Guid id, DealAccountingRequest request, CancellationToken cancellationToken = default)
    {
        Checks.Length(request.VatPeriod, Deal.MaxVatPeriodLength);
        var deal = await FindAsync(id, cancellationToken);
        deal.SetAccounting(Checks.Price(request.BankAmount), Checks.Price(request.BankPlanned), Checks.Price(request.UtilityFee),
            request.IsUtilityFeePaid, Checks.Price(request.VatPaid), request.VatPeriod, Checks.Price(request.VatPending));
        await _deals.SaveChangesAsync(cancellationToken);
        return DealFigures.One(deal);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var deal = await FindAsync(id, cancellationToken);
        deal.Delete();
        await _deals.SaveChangesAsync(cancellationToken);
    }

    public async Task<DealResponse> AddPaymentAsync(Guid dealId, PaymentRequest request, CancellationToken cancellationToken = default)
    {
        var deal = await FindAsync(dealId, cancellationToken);
        _deals.Add(CreatePayment(deal, request));
        await _deals.SaveChangesAsync(cancellationToken);
        return DealFigures.One(deal);
    }

    public async Task<DealResponse> UpdatePaymentAsync(Guid paymentId, PaymentRequest request, CancellationToken cancellationToken = default)
    {
        Validate(request);
        var payment = await FindPaymentAsync(paymentId, cancellationToken);
        payment.Edit(Checks.Cents(request.Amount), request.Date, request.Method, request.Note);
        await _deals.SaveChangesAsync(cancellationToken);
        return await ReadAsync(payment.DealId, cancellationToken);
    }

    public async Task DeletePaymentAsync(Guid paymentId, CancellationToken cancellationToken = default)
    {
        var payment = await FindPaymentAsync(paymentId, cancellationToken);
        payment.Delete();
        await _deals.SaveChangesAsync(cancellationToken);
    }

    private static Payment CreatePayment(Deal deal, PaymentRequest request)
    {
        Validate(request);
        return new Payment(Guid.CreateVersion7(), deal.ProjectId, deal.Id, Checks.Cents(request.Amount), request.Date, request.Method,
            request.Note);
    }

    private static void Validate(PaymentRequest request)
    {
        Checks.Amount(request.Amount);
        Checks.Date(request.Date);
        Checks.Known(request.Method);
        Checks.Length(request.Note, Payment.MaxNoteLength);
    }

    private static void Validate(DealRequest request)
    {
        Checks.Known(request.Kind);
        Checks.Buyer(request.BuyerName, Deal.MaxBuyerLength);
        Checks.Length(request.Phone, Deal.MaxPhoneLength);
        Checks.Length(request.Note, Deal.MaxNoteLength);
        Checks.Date(request.SignedOn);
        if (Checks.Price(request.Price) == 0 && request.Kind == DealKind.Sale)
        {
            throw new InvalidRequestException(ErrorCode.PriceInvalid, "A sale needs a price.");
        }
    }

    private async Task<Deal> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _deals.FindAsync(id, cancellationToken) ?? throw new RecordNotFoundException($"Deal {id} does not exist.");
    }

    private async Task<Payment> FindPaymentAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _deals.FindPaymentAsync(id, cancellationToken) ?? throw new RecordNotFoundException($"Payment {id} does not exist.");
    }

    private async Task<DealResponse> ReadAsync(Guid id, CancellationToken cancellationToken)
    {
        return DealFigures.One(await FindAsync(id, cancellationToken));
    }
}
