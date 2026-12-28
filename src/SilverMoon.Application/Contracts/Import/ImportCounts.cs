namespace SilverMoon.Application.Contracts;

public record ImportCounts
{
    public required int Apartments { get; init; }
    public required int Commercial { get; init; }
    public required int Parking { get; init; }
    public required int Deals { get; init; }
    public required int Payments { get; init; }
    public required int PaymentsWithDate { get; init; }
    public required int Expenses { get; init; }
    public required int FundingSources { get; init; }
    public required int FundingEntries { get; init; }
    public required int BudgetItems { get; init; }
    public required int Calculations { get; init; }
}
