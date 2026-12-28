namespace BuildMore.Application.Contracts;

public record ImportDifference
{
    public required ImportReason Reason { get; init; }
    public required decimal Amount { get; init; }
}
