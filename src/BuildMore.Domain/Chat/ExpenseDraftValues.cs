using BuildMore.Domain.Common;

namespace BuildMore.Domain.Chat;

/// <summary>What is known so far about an expense somebody asked the assistant to add; what the form fills in itself is never missing.</summary>
public record ExpenseDraftValues
{
    public string? Name { get; init; }

    public decimal? Amount { get; init; }

    public Currency Currency { get; init; } = Currency.GEL;

    public required DateOnly Date { get; init; }

    /// <summary>The category by its name; null leaves the choice to the app, as an empty field in the form does.</summary>
    public string? Category { get; init; }

    public string? Supplier { get; init; }

    public bool IsConstruction { get; init; } = true;

    public string? PaidBy { get; init; }

    public PaymentMethod? Method { get; init; }

    public string? Note { get; init; }

    /// <summary>Whether it has everything the expense form requires.</summary>
    public bool IsComplete()
    {
        return Name is not null && Amount is not null;
    }
}
