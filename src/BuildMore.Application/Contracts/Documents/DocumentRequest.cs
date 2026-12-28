namespace BuildMore.Application.Contracts;

public record DocumentRequest
{
    public required string Name { get; init; }
    public required Guid GroupId { get; init; }
    public Guid? UnitId { get; init; }
}
