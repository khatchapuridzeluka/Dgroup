using Dgroup.Domain.Activity;

namespace Dgroup.Application.Contracts;

public record RestoreRequest
{
    public required RecordType RecordType { get; init; }
    public required IReadOnlyList<Guid> Ids { get; init; }
}
