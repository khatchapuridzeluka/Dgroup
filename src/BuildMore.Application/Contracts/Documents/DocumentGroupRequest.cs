namespace BuildMore.Application.Contracts;

public record DocumentGroupRequest
{
    public required string Name { get; init; }
}
