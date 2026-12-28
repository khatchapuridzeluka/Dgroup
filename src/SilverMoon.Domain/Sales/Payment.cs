using SilverMoon.Domain.Activity;
using SilverMoon.Domain.Common;

namespace SilverMoon.Domain.Sales;

/// <summary>Money received from a buyer, in dollars. The date is unknown only for payments that came from the workbook without one.</summary>
public class Payment : TrackedRecord
{
    public const int MaxNoteLength = 500;
    public const int MaxSourceLength = 80;

    private Payment()
    {
    }

    public Payment(
        Guid id, Guid projectId, Guid dealId, decimal amount, DateOnly? date, PaymentMethod? method, string? note, string? source = null)
        : base(id, projectId)
    {
        DealId = dealId;
        Source = Text.OrNull(source);
        Edit(amount, date, method, note);
    }

    public Guid DealId { get; private set; }

    public Deal? Deal { get; private set; }

    public decimal Amount { get; private set; }

    public DateOnly? Date { get; private set; }

    public PaymentMethod? Method { get; private set; }

    public string? Note { get; private set; }

    /// <summary>The cell it was imported from, for example "განშლა2!K11"; null when somebody added it here.</summary>
    public string? Source { get; private set; }

    public override RecordType RecordType => RecordType.Payment;

    public override string Title => Deal is null ? Money.Text(Amount, Currency.USD) : $"{Deal.BuyerName}, {Money.Text(Amount, Currency.USD)}";

    public void Edit(decimal amount, DateOnly? date, PaymentMethod? method, string? note)
    {
        Amount = amount;
        Date = date;
        Method = method;
        Note = Text.OrNull(note);
    }
}
