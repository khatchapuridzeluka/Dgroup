namespace BuildMore.Application.Contracts;

public record ImportCounts
{
    public required int Apartments { get; init; }
    public required int Commercial { get; init; }
    public required int Parking { get; init; }
    public required int Deals { get; init; }
    public required int Payments { get; init; }
    public required int PaymentsWithDate { get; init; }
    public required int Expenses { get; init; }
}
