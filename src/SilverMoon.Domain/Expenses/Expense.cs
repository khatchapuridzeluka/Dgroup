using SilverMoon.Domain.Activity;
using SilverMoon.Domain.Common;

namespace SilverMoon.Domain.Expenses;

/// <summary>
/// One line of the expense journal. A negative amount is money that came back. An amount of 0 exists only in lines imported
/// without one, for example a delivery on credit, so nothing written in the workbook is lost.
/// </summary>
public class Expense : TrackedRecord
{
    public const int MaxNameLength = 160;
    public const int MaxSupplierLength = 200;
    public const int MaxPaidByLength = 80;
    public const int MaxNoteLength = 1000;
    public const int MaxSourceLength = 80;

    private Expense()
    {
    }

    public Expense(
        Guid id, Guid projectId, DateOnly date, string name, string? supplier, Guid categoryId, decimal amount, Currency currency,
        bool isConstruction, PaymentMethod? method, string? paidBy, string? note, string? source = null)
        : base(id, projectId)
    {
        Source = Text.OrNull(source);
        Edit(date, name, supplier, categoryId, amount, currency, isConstruction, method, paidBy, note);
    }

    public DateOnly Date { get; private set; }

    public string Name { get; private set; } = null!;

    /// <summary>The company or worker who was paid, or a detail such as the quantity; the workbook's "კომპანია" column.</summary>
    public string? Supplier { get; private set; }

    public Guid CategoryId { get; private set; }

    public decimal Amount { get; private set; }

    public Currency Currency { get; private set; }

    /// <summary>The workbook keeps construction and other expenses in separate columns.</summary>
    public bool IsConstruction { get; private set; }

    public PaymentMethod? Method { get; private set; }

    public string? PaidBy { get; private set; }

    public string? Note { get; private set; }

    /// <summary>The row it was imported from, for example "ანგარიში!78"; null when somebody added it here.</summary>
    public string? Source { get; private set; }

    public override RecordType RecordType => RecordType.Expense;

    public override string Title => $"{Name}, {Money.Text(Amount, Currency)}";

    public void Edit(
        DateOnly date, string name, string? supplier, Guid categoryId, decimal amount, Currency currency, bool isConstruction,
        PaymentMethod? method, string? paidBy, string? note)
    {
        Date = date;
        Name = name.Trim();
        Supplier = Text.OrNull(supplier);
        CategoryId = categoryId;
        Amount = amount;
        Currency = currency;
        IsConstruction = isConstruction;
        Method = method;
        PaidBy = Text.OrNull(paidBy);
        Note = Text.OrNull(note);
    }

    public void MoveToCategory(Guid categoryId)
    {
        CategoryId = categoryId;
    }
}
