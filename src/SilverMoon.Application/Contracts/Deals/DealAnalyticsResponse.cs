namespace SilverMoon.Application.Contracts;

/// <summary>How the buyers pay. Money is in dollars; reservations and barters are left out.</summary>
public record DealAnalyticsResponse
{
    public decimal? AveragePrice { get; init; }
    public decimal? AveragePayment { get; init; }

    /// <summary>What came in per month, over the months with a dated payment and those between them.</summary>
    public decimal? MonthAverage { get; init; }

    /// <summary>What the five buyers with the largest debts owe together.</summary>
    public required decimal LargestDebts { get; init; }

    /// <summary>Every month from the first dated payment to the last.</summary>
    public required IReadOnlyList<ReceivedMonth> Months { get; init; }

    /// <summary>The sales by how much of them is paid, the most paid first.</summary>
    public required IReadOnlyList<DealGroup> Progress { get; init; }
    public required DealGroup WithMortgage { get; init; }
    public required DealGroup WithoutMortgage { get; init; }
    public required DealGroup Registered { get; init; }
    public required DealGroup NotRegistered { get; init; }
}
