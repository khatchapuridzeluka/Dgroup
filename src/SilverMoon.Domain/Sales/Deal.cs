using SilverMoon.Domain.Activity;
using SilverMoon.Domain.Common;

namespace SilverMoon.Domain.Sales;

/// <summary>
/// One unit and its buyer: a sale, a reservation, or a barter (the unit given instead of money). What is paid and what is
/// left always come from the payments and are never stored.
/// </summary>
public class Deal : TrackedRecord
{
    public const int MaxBuyerLength = 120;
    public const int MaxPhoneLength = 40;
    public const int MaxVatPeriodLength = 60;
    public const int MaxNoteLength = 1000;

    /// <summary>A debt this small, in dollars, is a rounding difference and the deal counts as paid.</summary>
    public const decimal PaidTolerance = 5;

    private readonly List<Payment> _payments = [];

    private Deal()
    {
    }

    public Deal(
        Guid id, Guid projectId, Guid unitId, DealKind kind, string buyerName, string? phone, decimal price, DateOnly? signedOn,
        bool isMortgage, bool isRegistered, string? note)
        : base(id, projectId)
    {
        UnitId = unitId;
        Edit(kind, buyerName, phone, price, signedOn, isMortgage, isRegistered, note);
    }

    public Guid UnitId { get; private set; }

    public Unit? Unit { get; private set; }

    public DealKind Kind { get; private set; }

    public string BuyerName { get; private set; } = null!;

    public string? Phone { get; private set; }

    /// <summary>The agreed price in dollars; 0 for a reservation or barter without one.</summary>
    public decimal Price { get; private set; }

    public DateOnly? SignedOn { get; private set; }

    public bool IsMortgage { get; private set; }

    /// <summary>The sale is registered in the buyer's name ("გაფორმებული").</summary>
    public bool IsRegistered { get; private set; }

    public string? Note { get; private set; }

    /// <summary>Dollars of this deal that already went through the bank.</summary>
    public decimal? BankAmount { get; private set; }

    /// <summary>Dollars this deal still has to bring to the bank.</summary>
    public decimal? BankPlanned { get; private set; }

    /// <summary>What the buyer pays for connecting gas, water and electricity, in lari.</summary>
    public decimal? UtilityFee { get; private set; }

    public bool IsUtilityFeePaid { get; private set; }

    /// <summary>Lari of this deal the VAT is already paid on.</summary>
    public decimal? VatPaid { get; private set; }

    /// <summary>When that VAT was paid, as people write it: a month or a date.</summary>
    public string? VatPeriod { get; private set; }

    /// <summary>Lari of this deal the VAT is not paid on yet.</summary>
    public decimal? VatPending { get; private set; }

    public IReadOnlyList<Payment> Payments => _payments;

    public decimal Paid => _payments.Where(p => !p.IsDeleted).Sum(p => p.Amount);

    public decimal Remaining => Math.Max(0, Price - Paid);

    public bool IsPaid => Price > 0 && Price - Paid <= PaidTolerance;

    public override RecordType RecordType => RecordType.Deal;

    public override string Title
    {
        get
        {
            var buyer = Unit is null ? BuyerName : $"{Unit.Title}, {BuyerName}";
            return Price > 0 ? $"{buyer}, {Money.Text(Price, Currency.USD)}" : buyer;
        }
    }

    public void Edit(
        DealKind kind, string buyerName, string? phone, decimal price, DateOnly? signedOn, bool isMortgage, bool isRegistered, string? note)
    {
        Kind = kind;
        BuyerName = buyerName.Trim();
        Phone = Text.OrNull(phone);
        Price = price;
        SignedOn = signedOn;
        IsMortgage = isMortgage;
        IsRegistered = isRegistered;
        Note = Text.OrNull(note);
    }

    public void SetAccounting(
        decimal? bankAmount, decimal? bankPlanned, decimal? utilityFee, bool isUtilityFeePaid, decimal? vatPaid, string? vatPeriod,
        decimal? vatPending)
    {
        BankAmount = bankAmount;
        BankPlanned = bankPlanned;
        UtilityFee = utilityFee;
        IsUtilityFeePaid = utilityFee is not null && isUtilityFeePaid;
        VatPaid = vatPaid;
        VatPeriod = Text.OrNull(vatPeriod);
        VatPending = vatPending;
    }

    public void AddPayment(Payment payment)
    {
        _payments.Add(payment);
    }
}
