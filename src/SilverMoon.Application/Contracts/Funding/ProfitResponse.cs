namespace SilverMoon.Application.Contracts;

/// <summary>
/// What would be left if everything free were sold, in dollars, worked out twice: from what is really spent so far, and
/// from the budget.
/// </summary>
public record ProfitResponse
{
    /// <summary>Signed sales.</summary>
    public required decimal Sales { get; init; }

    /// <summary>Free units, at their list prices or at the price per square metre that was asked for.</summary>
    public required decimal Free { get; init; }
    public required decimal FreeArea { get; init; }

    /// <summary>The price per square metre behind that amount; null when nothing free has an area.</summary>
    public decimal? FreePerM2 { get; init; }
    public required decimal Income { get; init; }

    /// <summary>Expenses so far, without interest and money returned to partners and lenders.</summary>
    public required decimal Costs { get; init; }

    /// <summary>Interest paid so far, from the partners and loans.</summary>
    public required decimal Interest { get; init; }
    public required decimal Profit { get; init; }

    /// <summary>Everything in the budget.</summary>
    public required decimal Planned { get; init; }
    public required decimal PlannedProfit { get; init; }
    public required IReadOnlyList<ProfitShare> Shares { get; init; }
}
