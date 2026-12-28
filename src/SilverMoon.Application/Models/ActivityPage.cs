using SilverMoon.Domain.Activity;

namespace SilverMoon.Application.Models;

public record ActivityPage
{
    public required IReadOnlyList<ActivityEntry> Entries { get; init; }
    public required int Count { get; init; }
}
