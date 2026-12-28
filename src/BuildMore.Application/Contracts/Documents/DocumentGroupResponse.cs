namespace BuildMore.Application.Contracts;

public record DocumentGroupResponse
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required int DocumentCount { get; init; }
}
