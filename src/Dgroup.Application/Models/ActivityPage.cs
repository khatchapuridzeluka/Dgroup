using Dgroup.Domain.Activity;

namespace Dgroup.Application.Models;

public record ActivityPage
{
    public required IReadOnlyList<ActivityEntry> Entries { get; init; }
    public required int Count { get; init; }
}
