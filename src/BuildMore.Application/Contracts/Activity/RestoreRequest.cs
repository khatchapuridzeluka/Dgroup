using BuildMore.Domain.Activity;

namespace BuildMore.Application.Contracts;

public record RestoreRequest
{
    public required RecordType RecordType { get; init; }
    public required IReadOnlyList<Guid> Ids { get; init; }
}
