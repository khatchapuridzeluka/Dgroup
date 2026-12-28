using SilverMoon.Application.Interfaces;
using SilverMoon.Domain.Activity;
using SilverMoon.Domain.Common;

namespace SilverMoon.Tests.Application.Fakes;

public class FakeImportStore : IImportStore
{
    public IReadOnlyList<TrackedRecord> Records { get; private set; } = [];
    public ActivityEntry? Entry { get; private set; }

    public Task SaveAsync(IReadOnlyList<TrackedRecord> records, ActivityEntry entry, CancellationToken cancellationToken = default)
    {
        Records = records;
        Entry = entry;
        return Task.CompletedTask;
    }
}
