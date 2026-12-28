using SilverMoon.Application.Interfaces;
using SilverMoon.Application.Models;
using SilverMoon.Domain.Activity;

namespace SilverMoon.Tests.Application.Fakes;

public class FakeActivityStore : IActivityStore
{
    public List<ActivityEntry> Entries { get; } = [];

    public Task<ActivityPage> GetPageAsync(
        Guid projectId, RecordType? recordType, ActivityAction? action, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new ActivityPage { Entries = Entries, Count = Entries.Count });
    }
}
